using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace HavenSoft.HexManiac.Core.ViewModels.Tools {

   // type a letter, arrow down, shouldn't update the text in the textbox

   public class FilteringComboOptions : ViewModelCore {
      private enum InteractionType { None, Text, DropDown, Update }
      private InteractionType interactionType;

      // Equal labels alone do not mean equal choices: portrait pixels and enum indices
      // can change after edits/repointing/reload while their display names stay the same.
      private sealed class OptionComparer : IEqualityComparer<ComboOption> {
         public static readonly OptionComparer Instance = new();
         public bool Equals(ComboOption left, ComboOption right) {
            if (ReferenceEquals(left, right)) return true;
            if (left is null || right is null || left.Text != right.Text || left.Index != right.Index || left.DisplayAsText != right.DisplayAsText) return false;
            if (left is VisualComboOption a && right is VisualComboOption b) {
               return a.PixelWidth == b.PixelWidth && a.PixelHeight == b.PixelHeight &&
                  a.SpriteScale == b.SpriteScale && a.DisplayIndex == b.DisplayIndex && a.Transparent == b.Transparent &&
                  a.PixelData.SequenceEqual(b.PixelData);
            }
            return left is not VisualComboOption && right is not VisualComboOption;
         }
         public int GetHashCode(ComboOption option) => option?.Index ?? 0;
      }

      public ObservableCollection<ComboOption> AllOptions { get; private set; }
      public ObservableCollection<ComboOption> FilteredOptions { get; private set; } = new();

      public bool CanFilter => AllOptions?.All(option => option.DisplayAsText) ?? false;

      // direct-editing the text updates the filter / opens the dropdown
      private string displayText, unlistedSelectionText;
      public string DisplayText {
         get => displayText;
         set {
            if (interactionType != InteractionType.None || AllOptions == null || displayText == value) return;
            interactionType = InteractionType.Text;
            dropDownIsOpen = true;
            displayText = value ?? string.Empty;
            FilteredOptions = new(AllOptions.Where(option => option.Text.MatchesPartial(displayText)).OrderBy(option => option.Text.SkipCount(displayText)));
            selectedIndex = FilteredOptions.Count == 0 ? -1 : 0;
            NotifyPropertiesChanged(nameof(FilteredOptions), nameof(SelectedIndex), nameof(DropDownIsOpen));
            interactionType = InteractionType.None;
         }
      }

      private int selectedIndex, committedIndex;
      public int SelectedIndex {
         get => selectedIndex;
         set {
            if (interactionType != InteractionType.None || !value.InRange(0, FilteredOptions.Count)) return;
            CompleteSelection(value);
         }
      }

      public int ModelValue => AllOptions != null && committedIndex.InRange(0, AllOptions.Count) ? AllOptions[committedIndex].Index : 0;

      private bool dropDownIsOpen;
      public bool DropDownIsOpen {
         get => dropDownIsOpen;
         set {
            if (interactionType != InteractionType.None || dropDownIsOpen == value) return;
            if (!value) { CompleteSelection(-1); return; }
            dropDownIsOpen = true;
            NotifyPropertyChanged(nameof(DropDownIsOpen));
         }
      }

      public void Update(IEnumerable<ComboOption> options, int selection) {
         if (interactionType != InteractionType.None) return;
         interactionType = InteractionType.Update;
         bool notifyOptions = false;

         // warning: this might be a performance sink. It might be faster to replace elements, rather than replacing the full collection.
         if (AllOptions == null || !AllOptions.SequenceEqual(options, OptionComparer.Instance)) {
            AllOptions = new(options);
            FilteredOptions = new(options);
            notifyOptions = true;
         } else if (selectedIndex == selection && !dropDownIsOpen) {
            // no need to notify, nothing changed
            interactionType = InteractionType.None;
            return;
         }

         if (!FilteredOptions.SequenceEqual(AllOptions)) { FilteredOptions = new(AllOptions); notifyOptions = true; }
         committedIndex = selectedIndex = selection.InRange(0, AllOptions.Count) ? selection : -1;
         dropDownIsOpen = false;
         unlistedSelectionText = selection.ToString();
         displayText = selectedIndex >= 0 ? AllOptions[selectedIndex].Text : unlistedSelectionText;

         if (notifyOptions) NotifyPropertiesChanged(nameof(CanFilter), nameof(AllOptions), nameof(FilteredOptions));
         NotifyPropertiesChanged(nameof(SelectedIndex), nameof(DisplayText), nameof(ModelValue));
         NotifyPropertyChanged(nameof(DropDownIsOpen));
         interactionType = InteractionType.None;
      }

      #region Keyboard Command Methods

      public void SelectUp() => SelectMove(-1);

      public void SelectDown() => SelectMove(1);

      public void SelectConfirm() => CompleteSelection(selectedIndex);

      private void SelectMove(int direction) {
         if (interactionType != InteractionType.None || FilteredOptions.Count == 0) return;
         var next = (selectedIndex + direction).LimitToRange(0, FilteredOptions.Count - 1);
         if (!dropDownIsOpen) { CompleteSelection(next); return; }
         interactionType = InteractionType.DropDown;
         selectedIndex = next;
         NotifyPropertyChanged(nameof(SelectedIndex));
         interactionType = InteractionType.None;
      }

      private void CompleteSelection(int index) {
         if (interactionType != InteractionType.None || AllOptions == null) return;
         interactionType = InteractionType.DropDown;
         var previous = committedIndex;
         if (index.InRange(0, FilteredOptions.Count)) committedIndex = AllOptions.IndexOf(FilteredOptions[index]);
         dropDownIsOpen = false;
         var changedOptions = !FilteredOptions.SequenceEqual(AllOptions);
         if (changedOptions) FilteredOptions = new(AllOptions);
         selectedIndex = committedIndex;
         if (selectedIndex >= 0) displayText = AllOptions[selectedIndex].Text;
         else displayText = unlistedSelectionText;
         if (changedOptions) NotifyPropertyChanged(nameof(FilteredOptions));
         NotifyPropertiesChanged(nameof(SelectedIndex), nameof(DisplayText), nameof(DropDownIsOpen));
         if (previous != committedIndex) NotifyPropertyChanged(nameof(ModelValue));
         interactionType = InteractionType.None;
      }

      #endregion
   }
}
