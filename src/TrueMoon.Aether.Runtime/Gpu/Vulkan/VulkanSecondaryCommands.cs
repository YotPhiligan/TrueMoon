using System.Diagnostics;
using Silk.NET.Vulkan;
using TrueMoon.Aether.Runtime.Execution;
using TrueMoon.Aether.Runtime.Gpu.Surfaces;

namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

// Each slot owns its pair. The lane, not the physical worker, has exclusive use of
// the pool for a batch. No pool reset occurs until the slot has been retired.
internal sealed unsafe class VulkanSecondaryCommands(Vk vk, Device device, uint family) : IDisposable
{
    private readonly CommandPool[] _pools = new CommandPool[2];
    private readonly CommandBuffer[] _buffers = new CommandBuffer[2];

    internal void Record(AetherWorkers workers, RenderPass pass, Framebuffer framebuffer,
        Action<CommandBuffer> first, Action<CommandBuffer> second, GpuFrameWork? timing)
    {
        long a = 0, b = 0, c = 0, d = 0;
        workers.RunBatch([
            new(WorkPriority.Frame, () => RecordLane(0, pass, framebuffer, first, out a, out b)),
            new(WorkPriority.Frame, () => RecordLane(1, pass, framebuffer, second, out c, out d))
        ]);
        long overlap = Math.Max(0, Math.Min(b, d) - Math.Max(a, c));
        workers.Vulkan.Recorded(overlap);
        if (timing != null)
        {
            timing.SecondaryBuffers = 2;
            timing.RecordingOverlap = overlap;
        }
    }

    private void RecordLane(int lane, RenderPass pass, Framebuffer framebuffer, Action<CommandBuffer> record,
        out long start, out long end)
    {
        if (_pools[lane].Handle == 0)
        {
            var info = new CommandPoolCreateInfo
            {
                SType = StructureType.CommandPoolCreateInfo, QueueFamilyIndex = family,
                Flags = CommandPoolCreateFlags.TransientBit
            };
            Check(vk.CreateCommandPool(device, in info, null, out _pools[lane]));
        }
        Check(vk.ResetCommandPool(device, _pools[lane], 0));
        if (_buffers[lane].Handle == 0)
        {
            var allocate = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo, Level = CommandBufferLevel.Secondary,
                CommandPool = _pools[lane], CommandBufferCount = 1
            };
            Check(vk.AllocateCommandBuffers(device, in allocate, out _buffers[lane]));
        }
        var inheritance = new CommandBufferInheritanceInfo
        {
            SType = StructureType.CommandBufferInheritanceInfo, RenderPass = pass, Framebuffer = framebuffer
        };
        var begin = new CommandBufferBeginInfo
        {
            SType = StructureType.CommandBufferBeginInfo, PInheritanceInfo = &inheritance,
            Flags = CommandBufferUsageFlags.OneTimeSubmitBit | CommandBufferUsageFlags.RenderPassContinueBit
        };
        start = Stopwatch.GetTimestamp();
        Check(vk.BeginCommandBuffer(_buffers[lane], in begin));
        record(_buffers[lane]);
        Check(vk.EndCommandBuffer(_buffers[lane]));
        end = Stopwatch.GetTimestamp();
    }

    internal void Execute(CommandBuffer primary)
    {
        fixed (CommandBuffer* commands = _buffers)
            vk.CmdExecuteCommands(primary, 2, commands);
    }

    private static void Check(Result result)
    {
        if (result != Result.Success) throw new IOException("Vulkan secondary recording failed: " + result);
    }

    public void Dispose()
    {
        for (int i = 0; i < _pools.Length; i++)
        {
            if (_pools[i].Handle != 0) vk.DestroyCommandPool(device, _pools[i], null);
            _pools[i] = default;
            _buffers[i] = default;
        }
    }
}
