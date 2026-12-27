using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace LocationForwarderPatch
{
    public class Program
    {
        public static async Task<int> Main(string[] args)
        {
            return await SynthesisPipeline.Instance
                .AddPatch<ISkyrimMod, ISkyrimModGetter>(RunPatch)
                .SetTypicalOpen(GameRelease.SkyrimSE, "SynthesisLocationForwarderPatch.esp")
                .Run(args);
        }

        public static void RunPatch(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            var cellsWithLocations = new Dictionary<FormKey, ICellGetter>();
            foreach (var listing in state.LoadOrder.ListedOrder)
            {
                if (listing.Mod is not { } mod)
                {
                    continue;
                }

                foreach (var cell in mod.EnumerateMajorRecords<ICellGetter>())
                {
                    if (!cell.IsDeleted && !cell.Location.IsNull)
                    {
                        cellsWithLocations[cell.FormKey] = cell;
                    }
                }
            }

            var patched = 0;
            foreach (var (formKey, sourceCell) in cellsWithLocations)
            {
                if (!state.LinkCache.TryResolveContext<ICell, ICellGetter>(formKey, out var winningContext))
                {
                    Console.WriteLine($"Skipping {CellLabel(sourceCell)}: winning override could not be resolved.");
                    continue;
                }

                if (winningContext.Record.IsDeleted)
                {
                    continue;
                }

                if (winningContext.Record.Location.Equals(sourceCell.Location))
                {
                    continue;
                }

                var patchCell = winningContext.GetOrAddAsOverride(state.PatchMod);
                patchCell.Location.SetTo(sourceCell.Location);
                patched++;
                Console.WriteLine($"Forwarded location on {CellLabel(sourceCell)} from {winningContext.ModKey.FileName}.");
            }

            Console.WriteLine($"Forwarded locations on {patched} cell(s), using the latest non-null location in load order.");
        }

        private static string CellLabel(ICellGetter cell)
        {
            return cell.EditorID ?? cell.FormKey.ToString();
        }
    }
}
