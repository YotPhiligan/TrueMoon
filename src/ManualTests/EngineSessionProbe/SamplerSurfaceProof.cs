using System.Numerics;
using Silk.NET.OpenGL;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Rendering;

namespace EngineSessionProbe;

internal static class SamplerSurfaceProof
{
    internal static readonly byte[] Pixels = [255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 255, 255];
    private static readonly Vector2[] Uvs = [new(.4375f, .25f), new(1.25f, .25f), new(.25f, -.25f)];

    internal static MeshDefinition CreateMesh()
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<uint>();
        var slots = new List<MeshSlot>();
        for (var column = 0; column < 3; column++)
        {
            var first = (uint)indices.Count;
            for (var row = 0; row < Uvs.Length; row++)
            {
                var center = Position(column, row);
                const float half = .21f;
                var index = (uint)vertices.Count;
                vertices.AddRange([center + new Vector3(-half, half, 0), center + new Vector3(half, half, 0),
                    center + new Vector3(half, -half, 0), center + new Vector3(-half, -half, 0)]);
                uv.AddRange(Enumerable.Repeat(Uvs[row], 4));
                indices.AddRange([index, index + 1, index + 2, index, index + 2, index + 3]);
            }
            slots.Add(new(new Guid(column + 1, 0, 0, new byte[8]), first, (uint)indices.Count - first));
        }
        return new(vertices, uv, indices, slots, new(new(-1, -1, 0), new(1, 1, 0)));
    }

    internal sealed record Sample(RenderTextureSampler Sampler, int Row, int X, int Y, string ExpectedRgba, string ActualRgba);

    internal static Sample[] CheckPixels(byte[] rgba, int width, int height, IReadOnlyList<RenderTextureSampler> policies)
    {
        var result = new List<Sample>();
        for (var column = 0; column < policies.Count; column++)
        for (var row = 0; row < Uvs.Length; row++)
        {
            var position = Vector4.Transform(new Vector4(Position(column, row), 1), Projection(width, height));
            var x = (int)((position.X / position.W + 1) * width / 2);
            var y = (int)((position.Y / position.W + 1) * height / 2);
            var expected = Expected(policies[column], row);
            var pixel = rgba.AsSpan((y * width + x) * 4, 4);
            for (var channel = 0; channel < 4; channel++)
                if (Math.Abs(pixel[channel] - expected[channel]) > 2)
                    throw new InvalidDataException($"Sampler {policies[column]} UV {Uvs[row]} at ({x},{y}) expected {Convert.ToHexString(expected)} got {Convert.ToHexString(pixel)}.");
            result.Add(new(policies[column], row, x, y, Convert.ToHexString(expected), Convert.ToHexString(pixel)));
        }
        return [.. result];
    }

    private static Vector3 Position(int column, int row) => new((column - 1) * .72f, (1 - row) * .64f, 0);
    internal static Matrix4x4 Projection(int width, int height, float distance = 4) =>
        PerspectiveCamera.Default.CreateViewProjection(Matrix4x4.CreateTranslation(0, 0, distance), width, height);

    private static byte[] Expected(RenderTextureSampler sampler, int row) => (sampler, row) switch
    {
        (RenderTextureSampler.LinearClamp, 0) => [Encode(.625), Encode(.375), 0, 255],
        (RenderTextureSampler.NearestRepeat, 1) => [255, 0, 0, 255],
        (RenderTextureSampler.NearestRepeat, 2) => [0, 0, 255, 255],
        (_, 1) => [0, 255, 0, 255],
        _ => [255, 0, 0, 255]
    };

    private static byte Encode(double value) => (byte)Math.Round(255 * (1.055 * Math.Pow(value, 1 / 2.4) - .055));

    internal static unsafe byte[] DrawOpenGl(GL gl, MeshDefinition mesh, BaseColorTextureDefinition texture,
        IReadOnlyList<RenderTextureSampler> policies, int width, int height, Matrix4x4 transform)
    {
        var oldDrawFramebuffer = gl.GetInteger(GetPName.DrawFramebufferBinding);
        var oldReadFramebuffer = gl.GetInteger(GetPName.ReadFramebufferBinding);
        var oldVertexArray = gl.GetInteger(GetPName.VertexArrayBinding);
        var oldProgram = gl.GetInteger(GetPName.CurrentProgram);
        var oldVertexBuffer = gl.GetInteger(GetPName.ArrayBufferBinding);
        var activeTexture = gl.GetInteger(GetPName.ActiveTexture);
        gl.ActiveTexture(TextureUnit.Texture0);
        var oldTexture = gl.GetInteger(GetPName.TextureBinding2D);
        var oldSampler = gl.GetInteger(GetPName.SamplerBinding);
        var oldPackBuffer = gl.GetInteger(GetPName.PixelPackBufferBinding);
        var oldUnpackBuffer = gl.GetInteger(GetPName.PixelUnpackBufferBinding);
        var oldPackRowLength = gl.GetInteger(GetPName.PackRowLength);
        var oldUnpackRowLength = gl.GetInteger(GetPName.UnpackRowLength);
        var oldViewport = stackalloc int[4];
        gl.GetInteger(GetPName.Viewport, oldViewport);
        var oldClear = stackalloc float[4];
        gl.GetFloat(GetPName.ColorClearValue, oldClear);
        var capabilities = new[] { EnableCap.Blend, EnableCap.CullFace, EnableCap.DepthTest, EnableCap.ScissorTest, EnableCap.FramebufferSrgb };
        var enabled = capabilities.Select(gl.IsEnabled).ToArray();
        var framebuffer = gl.GenFramebuffer();
        var color = gl.GenTexture();
        var source = gl.GenTexture();
        var vao = gl.GenVertexArray();
        var vbo = gl.GenBuffer();
        var ibo = gl.GenBuffer();
        var program = gl.CreateProgram();
        uint vertexShader = 0, fragmentShader = 0;
        try
        {
            vertexShader = Compile(gl, ShaderType.VertexShader, """
                #version 330 core
                layout(location=0) in vec3 position;
                layout(location=1) in vec2 uv;
                uniform mat4 transform;
                out vec2 texcoord;
                void main() {
                    gl_Position = transform * vec4(position, 1);
                    gl_Position.y = -gl_Position.y;
                    texcoord = uv;
                }
                """);
            fragmentShader = Compile(gl, ShaderType.FragmentShader, """
                #version 330 core
                in vec2 texcoord;
                uniform sampler2D baseColor;
                out vec4 color;
                void main() {
                    vec3 linear = texture(baseColor, texcoord).rgb;
                    color = vec4(mix(1.055 * pow(linear, vec3(1.0/2.4)) - 0.055, 12.92 * linear,
                        lessThanEqual(linear, vec3(0.0031308))), 1);
                }
                """);
            gl.AttachShader(program, vertexShader);
            gl.AttachShader(program, fragmentShader);
            gl.LinkProgram(program);
            gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out var linked);
            if (linked == 0) throw new InvalidOperationException(gl.GetProgramInfoLog(program));
            gl.UseProgram(program);
            foreach (var capability in capabilities) gl.Disable(capability);
            gl.BindSampler(0, 0);
            gl.BindBuffer(BufferTargetARB.PixelPackBuffer, 0);
            gl.BindBuffer(BufferTargetARB.PixelUnpackBuffer, 0);
            gl.PixelStore(PixelStoreParameter.PackRowLength, 0);
            gl.PixelStore(PixelStoreParameter.UnpackRowLength, 0);
            gl.BindTexture(TextureTarget.Texture2D, color);
            gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba8, (uint)width, (uint)height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, null);
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
            gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, color, 0);
            if (gl.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != GLEnum.FramebufferComplete)
                throw new InvalidOperationException("OpenGL sampler framebuffer is incomplete.");
            gl.Viewport(0, 0, (uint)width, (uint)height);
            gl.ClearColor(.04f, .06f, .10f, 1);
            gl.Clear(ClearBufferMask.ColorBufferBit);
            gl.BindTexture(TextureTarget.Texture2D, source);
            fixed (byte* data = texture.Pixels.AsSpan())
                gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Srgb8Alpha8, (uint)texture.Width, (uint)texture.Height,
                    0, PixelFormat.Rgba, PixelType.UnsignedByte, data);
            if (policies.Contains(RenderTextureSampler.LinearClampMip))
                gl.GenerateMipmap(TextureTarget.Texture2D);
            gl.Uniform1(gl.GetUniformLocation(program, "baseColor"), 0);
            gl.UniformMatrix4(gl.GetUniformLocation(program, "transform"), 1, false, &transform.M11);
            var vertices = new float[mesh.Vertices.Length * 5];
            for (var i = 0; i < mesh.Vertices.Length; i++)
            {
                var position = mesh.Vertices[i];
                var uv = mesh.Uv0[i];
                vertices[i * 5] = position.X;
                vertices[i * 5 + 1] = position.Y;
                vertices[i * 5 + 2] = position.Z;
                vertices[i * 5 + 3] = uv.X;
                vertices[i * 5 + 4] = uv.Y;
            }
            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
            fixed (void* data = vertices)
                gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), data, BufferUsageARB.StaticDraw);
            gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, ibo);
            fixed (uint* data = mesh.Indices.AsSpan())
                gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(mesh.Indices.Length * sizeof(uint)), data, BufferUsageARB.StaticDraw);
            gl.EnableVertexAttribArray(0);
            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), null);
            gl.EnableVertexAttribArray(1);
            gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), (void*)(3 * sizeof(float)));
            for (var i = 0; i < mesh.Slots.Length; i++)
            {
                var mode = policies[i];
                var filter = mode is RenderTextureSampler.LinearClamp or RenderTextureSampler.LinearClampMip ? GLEnum.Linear : GLEnum.Nearest;
                var minFilter = mode == RenderTextureSampler.LinearClampMip ? GLEnum.LinearMipmapLinear : filter;
                var address = mode == RenderTextureSampler.NearestRepeat ? GLEnum.Repeat : GLEnum.ClampToEdge;
                gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)minFilter);
                gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)filter);
                gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)address);
                gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)address);
                var slot = mesh.Slots[i];
                gl.DrawElements(PrimitiveType.Triangles, slot.IndexCount, DrawElementsType.UnsignedInt, (void*)(slot.FirstIndex * sizeof(uint)));
            }
            var pixels = new byte[checked(width * height * 4)];
            fixed (byte* data = pixels)
                gl.ReadPixels(0, 0, (uint)width, (uint)height, PixelFormat.Rgba, PixelType.UnsignedByte, data);
            if (gl.GetError() is var error && error != GLEnum.NoError) throw new InvalidOperationException($"OpenGL sampler probe: {error}.");
            var rowLength = width * 4;
            var savedRow = new byte[rowLength];
            for (var y = 0; y < height / 2; y++)
            {
                var top = pixels.AsSpan(y * rowLength, rowLength);
                var bottom = pixels.AsSpan((height - y - 1) * rowLength, rowLength);
                top.CopyTo(savedRow); bottom.CopyTo(top); savedRow.CopyTo(bottom);
            }
            return pixels;
        }
        finally
        {
            gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, (uint)oldDrawFramebuffer);
            gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, (uint)oldReadFramebuffer);
            gl.BindVertexArray((uint)oldVertexArray);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, (uint)oldVertexBuffer);
            gl.BindTexture(TextureTarget.Texture2D, (uint)oldTexture);
            gl.BindSampler(0, (uint)oldSampler);
            gl.BindBuffer(BufferTargetARB.PixelPackBuffer, (uint)oldPackBuffer);
            gl.BindBuffer(BufferTargetARB.PixelUnpackBuffer, (uint)oldUnpackBuffer);
            gl.PixelStore(PixelStoreParameter.PackRowLength, oldPackRowLength);
            gl.PixelStore(PixelStoreParameter.UnpackRowLength, oldUnpackRowLength);
            gl.ActiveTexture((TextureUnit)activeTexture);
            gl.Viewport(oldViewport[0], oldViewport[1], (uint)oldViewport[2], (uint)oldViewport[3]);
            gl.ClearColor(oldClear[0], oldClear[1], oldClear[2], oldClear[3]);
            gl.UseProgram((uint)oldProgram);
            for (var i = 0; i < capabilities.Length; i++)
                if (enabled[i]) gl.Enable(capabilities[i]);
            gl.DeleteProgram(program);
            if (fragmentShader != 0) gl.DeleteShader(fragmentShader);
            if (vertexShader != 0) gl.DeleteShader(vertexShader);
            gl.DeleteBuffer(ibo);
            gl.DeleteBuffer(vbo);
            gl.DeleteVertexArray(vao);
            gl.DeleteTexture(source);
            gl.DeleteTexture(color);
            gl.DeleteFramebuffer(framebuffer);
        }
    }

    private static uint Compile(GL gl, ShaderType type, string source)
    {
        var shader = gl.CreateShader(type);
        gl.ShaderSource(shader, source);
        gl.CompileShader(shader);
        gl.GetShader(shader, ShaderParameterName.CompileStatus, out var compiled);
        if (compiled != 0) return shader;
        var error = gl.GetShaderInfoLog(shader);
        gl.DeleteShader(shader);
        throw new InvalidOperationException(error);
    }
}
