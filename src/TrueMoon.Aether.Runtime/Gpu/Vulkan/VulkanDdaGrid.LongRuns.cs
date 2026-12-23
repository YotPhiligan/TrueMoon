namespace TrueMoon.Aether.Runtime.Gpu.Vulkan;

internal sealed partial class VulkanDdaGrid
{
    // In a sorted cell list any qualifying run starting in the next MinRun
    // references must include their last element. Tags are unique per range.
    private void PackLongRuns(uint[] words, int references, int box, int limit, DdaStageTimings? stages)
    {
        int skipped = 0;
        var ids = _references;
        var ends = _groupEnds!;
        for (int cell = 0; cell < CellCount && box + BoxWords <= limit; cell++)
        {
            int end = _offsets[cell + 1];
            for (int start = _offsets[cell]; start + MinRun <= end && box + BoxWords <= limit;)
            {
                int last = start + MinRun - 1;
                int groupEnd = ends[ids[last]];
                if (groupEnd == 0)
                {
                    start += MinRun;
                    skipped += MinRun;
                    continue;
                }
                int first = ids[start];
                if (ends[first] != groupEnd)
                {
                    // Preserve a possible run that straddles the window boundary.
                    int next = last;
                    while (next > start + 1 && ends[ids[next - 1]] == groupEnd) next--;
                    skipped += next - start;
                    start = next;
                    continue;
                }
                int stop = Math.Min(end, start + MaxRun);
                if (ids[stop - 1] >= groupEnd)
                {
                    stop = last + 1;
                    while (ids[stop] < groupEnd) stop++;
                }
                var (lower, upper) = RunBounds(first, start, stop);
                WriteBox(words, references + start, box, first, stop - start, lower, upper);
                box += BoxWords;
                start = stop;
            }
        }
        if (stages != null) stages.SkippedReferences = skipped;
    }
}
