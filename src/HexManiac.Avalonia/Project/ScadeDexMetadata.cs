using System;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.Models.Runs;
using HavenSoft.HexManiac.Core.ViewModels;
using HavenSoft.HexManiac.Core.ViewModels.DataFormats;

namespace HavenSoft.HexManiac.AvaloniaUI.Project;

internal static class ScadeDexMetadata {
   public const string AnchorName = "data.pokedex.displayorder";
   private const string SpeciesNames = "data.pokemon.names";
   private const string Format = "[species:data.pokemon.names]1025";
   private const int RegionalList = 0x1A8E11E;
   private const int RegionalCount = RegionalList - 2;
   private const int SlotCount = 1025;
   private const int EndOfList = RegionalList + SlotCount * 2;
   private const int LoadDexViews = 0x160D3E4;
   private const int CountPointer = 0x160D55C;
   private const int ListPointer = 0x160D560;

   public static bool CanAdd(ViewPort view) {
      return view?.InitializationWorkload?.IsCompletedSuccessfully == true && CanAdd(view.Model);
   }

   private static bool CanAdd(IDataModel model) {
      // Identify the reviewed SCADE routine and its live references, independently of edits elsewhere in the ROM.
      if (model.Count < EndOfList || model.GetGameCode() != "BPRE0" ||
          (uint)model.ReadMultiByteValue(LoadDexViews, 4) != 0xB087B5F0 ||
          model.ReadPointer(CountPointer) != RegionalCount || model.ReadPointer(ListPointer) != RegionalList ||
          model.ReadMultiByteValue(RegionalCount, 2) != SlotCount) return false;

      var noChange = new NoDataChangeDeltaModel();
      if (model.GetAddressFromAnchor(noChange, -1, AnchorName) != Pointer.NULL ||
          !string.IsNullOrEmpty(model.GetAnchorFromAddress(-1, RegionalList))) return false;

      // An unnamed pointer destination is safe to format. Any existing format in the list belongs to the project.
      var firstRun = model.GetNextRun(RegionalList);
      if (firstRun.Start < EndOfList &&
          (firstRun.Start != RegionalList || firstRun is not NoInfoRun || model.GetNextRun(RegionalList + 1).Start < EndOfList)) return false;

      var namesAddress = model.GetAddressFromAnchor(noChange, -1, SpeciesNames);
      if (model.GetNextRun(namesAddress) is not ITableRun names || names.Start != namesAddress) return false;
      for (int address = RegionalList; address < EndOfList; address += 2) {
         var species = model.ReadMultiByteValue(address, 2);
         if (species <= 0 || species >= names.ElementCount) return false;
      }
      return true;
   }

   public static bool TryAdd(ViewPort view) {
      if (!CanAdd(view)) return false;
      var model = view.Model;
      var existing = model.GetNextRun(RegionalList);
      var sources = new SortedSpan<int>(ListPointer);
      if (existing.Start == RegionalList) sources = sources.Add(existing.PointerSources);
      var error = ArrayRun.TryParse(model, AnchorName, Format, RegionalList, sources, out var table);
      if (error.HasError) return false;

      var change = new NoDataChangeDeltaModel();
      try {
         model.ObserveAnchorWritten(change, AnchorName, table);
      } catch (InvalidOperationException) {
         if (change.HasAnyChange) change.Revert(model);
         return false;
      }
      view.ChangeHistory.ChangeCompleted();
      view.ChangeHistory.InsertCustomChange(change);
      view.ChangeHistory.ChangeCompleted();
      view.Refresh();
      return true;
   }
}
