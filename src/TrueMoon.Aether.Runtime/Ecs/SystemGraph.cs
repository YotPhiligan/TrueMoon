using System.Collections.Immutable;

namespace TrueMoon.Aether.Runtime.Ecs;

internal static class SystemGraph
{
    internal static EcsTaskGraph Compile(SystemPlan[] plans)
    {
        var byId = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < plans.Length; i++)
            if (!byId.TryAdd(plans[i].Id, i)) throw new ArgumentException($"Duplicate system ID: {plans[i].Id}.");
        var successors = new List<int>[plans.Length];
        for (var i = 0; i < successors.Length; i++) successors[i] = [];
        var degrees = new int[plans.Length]; var edges = new HashSet<(int, int)>();
        void Edge(int from, int to)
        {
            if (plans[from].Phase > plans[to].Phase) throw new ArgumentException("A system dependency contradicts phase order.");
            if (edges.Add((from, to))) { successors[from].Add(to); degrees[to]++; }
        }
        int Find(string id) => byId.TryGetValue(id, out var index) ? index : throw new ArgumentException($"Missing system dependency: {id}.");
        for (var i = 0; i < plans.Length; i++)
        {
            foreach (var id in plans[i].After) Edge(Find(id), i);
            foreach (var id in plans[i].Before) Edge(i, Find(id));
        }
        var ready = new PriorityQueue<int, (int Phase, int Index)>();
        for (var i = 0; i < plans.Length; i++) if (degrees[i] == 0) ready.Enqueue(i, ((int)plans[i].Phase, i));
        var order = new int[plans.Length]; var count = 0;
        while (ready.TryDequeue(out var index, out _))
        {
            order[count++] = index;
            foreach (var next in successors[index]) if (--degrees[next] == 0) ready.Enqueue(next, ((int)plans[next].Phase, next));
        }
        if (count != plans.Length) throw new ArgumentException("The system dependency graph contains a cycle.");
        // Orient hazards only after sorting. A backwards Before/After declaration
        // must never be reversed by a conflicting registration-order access.
        var nodes = ImmutableArray.CreateBuilder<EcsTaskNode>(count);
        var execution = new int[count];
        var incoming = new Dictionary<int, EcsDependency>[count];
        for (var i = 0; i < count; i++) { execution[order[i]] = i; incoming[i] = []; }
        void Link(int from, int to, EcsDependency reason)
            => incoming[to][from] = incoming[to].GetValueOrDefault(from) | reason;
        for (var i = 0; i < count; i++)
        {
            foreach (var id in plans[i].Before) Link(execution[i], execution[Find(id)], EcsDependency.Before);
            foreach (var id in plans[i].After) Link(execution[Find(id)], execution[i], EcsDependency.After);
        }
        var writers = new Dictionary<Type, int>();
        var readers = new Dictionary<Type, List<int>>();
        int floor = 0, depth = 0;
        for (var i = 0; i < count; i++)
        {
            var plan = plans[order[i]];
            if (i > 0 && plan.Phase != nodes[i - 1].Phase)
            {
                writers.Clear();
                readers.Clear();
                floor = depth + 1;
            }
            foreach (var type in plan.Reads)
            {
                if (plan.Writes.Contains(type)) continue;
                if (writers.TryGetValue(type, out var writer)) Link(writer, i, EcsDependency.ReadAfterWrite);
                if (!readers.TryGetValue(type, out var pending)) readers.Add(type, pending = []);
                pending.Add(i);
            }
            foreach (var type in plan.Writes)
            {
                if (writers.TryGetValue(type, out var writer)) Link(writer, i, EcsDependency.WriteAfterWrite);
                if (readers.Remove(type, out var pending))
                    foreach (var reader in pending) Link(reader, i, EcsDependency.WriteAfterRead);
                writers[type] = i;
            }
            int level = floor;
            foreach (var from in incoming[i].Keys) level = Math.Max(level, nodes[from].Level + 1);
            depth = Math.Max(depth, level);
            nodes.Add(new(plan.Id, plan.Phase, order[i], level, Names(plan.Reads), Names(plan.Writes),
                [.. incoming[i].OrderBy(p => p.Key).Select(p => new EcsTaskEdge(p.Key, p.Value))]));
        }
        return new(nodes.MoveToImmutable());

        static ImmutableArray<string> Names(IEnumerable<Type> types) =>
            [.. types.Select(t => t.FullName ?? t.Name).Order(StringComparer.Ordinal)];
    }
}
