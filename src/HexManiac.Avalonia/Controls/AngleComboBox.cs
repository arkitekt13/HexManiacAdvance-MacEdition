using System;
using System.Linq;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using HavenSoft.HexManiac.AvaloniaUI.Resources;
using HavenSoft.HexManiac.Core;
using HavenSoft.HexManiac.Core.ViewModels.Tools;

namespace HavenSoft.HexManiac.AvaloniaUI.Controls;

/// <summary>
/// Ported from HexManiac.WPF/Controls/AngleComboBox.xaml(.cs).
/// The WPF .xaml was an empty shell declaring only the base type, so the Avalonia port is
/// code-only; the visual template lives in GeneralResources.axaml, as it did in WPF.
/// DependencyProperty becomes StyledProperty.
/// </summary>
public class AngleComboBox : ComboBox {

   #region AngleDirection

   public static readonly StyledProperty<AngleDirection> DirectionProperty =
      AvaloniaProperty.Register<AngleComboBox, AngleDirection>(nameof(Direction), AngleDirection.None);

   public AngleDirection Direction {
      get => GetValue(DirectionProperty);
      set => SetValue(DirectionProperty, value);
   }

   #endregion

   #region LeftTop

   public static readonly StyledProperty<Point> LeftTopProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(LeftTop), new Point(0, 0));

   public Point LeftTop {
      get => GetValue(LeftTopProperty);
      set => SetValue(LeftTopProperty, value);
   }

   public static Point GetLeftTop(AvaloniaObject obj) => obj.GetValue(LeftTopProperty);
   public static void SetLeftTop(AvaloniaObject obj, Point value) => obj.SetValue(LeftTopProperty, value);

   #endregion

   #region LeftMiddle

   public static readonly StyledProperty<Point> LeftMiddleProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(LeftMiddle), new Point(0, 5));

   public Point LeftMiddle {
      get => GetValue(LeftMiddleProperty);
      set => SetValue(LeftMiddleProperty, value);
   }

   public static Point GetLeftMiddle(AvaloniaObject obj) => obj.GetValue(LeftMiddleProperty);
   public static void SetLeftMiddle(AvaloniaObject obj, Point value) => obj.SetValue(LeftMiddleProperty, value);

   #endregion

   #region LeftBottom

   public static readonly StyledProperty<Point> LeftBottomProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(LeftBottom), new Point(0, 10));

   public Point LeftBottom {
      get => GetValue(LeftBottomProperty);
      set => SetValue(LeftBottomProperty, value);
   }

   public static Point GetLeftBottom(AvaloniaObject obj) => obj.GetValue(LeftBottomProperty);
   public static void SetLeftBottom(AvaloniaObject obj, Point value) => obj.SetValue(LeftBottomProperty, value);

   #endregion

   #region RightTop

   public static readonly StyledProperty<Point> RightTopProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(RightTop), new Point(0, 0));

   public Point RightTop {
      get => GetValue(RightTopProperty);
      set => SetValue(RightTopProperty, value);
   }

   public static Point GetRightTop(AvaloniaObject obj) => obj.GetValue(RightTopProperty);
   public static void SetRightTop(AvaloniaObject obj, Point value) => obj.SetValue(RightTopProperty, value);

   #endregion

   #region RightMiddle

   public static readonly StyledProperty<Point> RightMiddleProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(RightMiddle), new Point(0, 5));

   public Point RightMiddle {
      get => GetValue(RightMiddleProperty);
      set => SetValue(RightMiddleProperty, value);
   }

   public static Point GetRightMiddle(AvaloniaObject obj) => obj.GetValue(RightMiddleProperty);
   public static void SetRightMiddle(AvaloniaObject obj, Point value) => obj.SetValue(RightMiddleProperty, value);

   #endregion

   #region RightBottom

   public static readonly StyledProperty<Point> RightBottomProperty =
      AvaloniaProperty.Register<AngleComboBox, Point>(nameof(RightBottom), new Point(0, 10));

   public Point RightBottom {
      get => GetValue(RightBottomProperty);
      set => SetValue(RightBottomProperty, value);
   }

   public static Point GetRightBottom(AvaloniaObject obj) => obj.GetValue(RightBottomProperty);
   public static void SetRightBottom(AvaloniaObject obj, Point value) => obj.SetValue(RightBottomProperty, value);

   #endregion

   #region HasOverflow

   /// WPF had a HasOverflow trigger that showed the full text as a tooltip when it was clipped.
   public static readonly StyledProperty<bool> HasOverflowProperty =
      AvaloniaProperty.Register<AngleComboBox, bool>(nameof(HasOverflow));

   public bool HasOverflow {
      get => GetValue(HasOverflowProperty);
      set => SetValue(HasOverflowProperty, value);
   }

   #endregion

   private FilteringComboOptions subscribed;
   private TextBox editableTextBox;
   private int itemsGeneration;
   private bool filterSubscriptionsAllowed;
   private string searchPrefix = string.Empty;
   private long lastSearchInput;

   // Optional one-way model index, unaffected by transient selection coercion when
   // an event panel swaps option objects. Ordinary/filterable combos keep their bindings.
   public static readonly StyledProperty<int?> BoundSelectionIndexProperty =
      AvaloniaProperty.Register<AngleComboBox, int?>(nameof(BoundSelectionIndex));

   public int? BoundSelectionIndex {
      get => GetValue(BoundSelectionIndexProperty);
      set => SetValue(BoundSelectionIndexProperty, value);
   }

   // Map navigation binds selection to a command-like setter. Search should only
   // move row focus while the popup is open, leaving Enter and click to commit.
   public static readonly StyledProperty<bool> PreviewTextSearchProperty =
      AvaloniaProperty.Register<AngleComboBox, bool>(nameof(PreviewTextSearch));

   public bool PreviewTextSearch {
      get => GetValue(PreviewTextSearchProperty);
      set => SetValue(PreviewTextSearchProperty, value);
   }

   protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) {
      base.OnPropertyChanged(change);
      if (change.Property == ItemsSourceProperty || change.Property == IsDropDownOpenProperty)
         searchPrefix = string.Empty;
      if (change.Property != ItemsSourceProperty && change.Property != BoundSelectionIndexProperty) return;
      RestoreBoundSelection();
   }

   private void RestoreBoundSelection() {
      var generation = ++itemsGeneration;
      if (BoundSelectionIndex == null) return;
      // A recycled event panel can replace its option objects after SelectedIndex was
      // evaluated. Selection is then coerced to -1, while the model keeps the same ID.
      // Read the current one-way model index after both bindings settle, never a cached ID.
      Dispatcher.UIThread.Post(() => {
         if (filterSubscriptionsAllowed && generation == itemsGeneration && BoundSelectionIndex is int index && index >= 0 && index < ItemCount)
            SetCurrentValue(SelectedIndexProperty, index);
      });
   }

   internal static bool IsPreviewPopupFocused(IInputElement focused) =>
      (focused is ComboBoxItem row ? ItemsControlFromItemContainer(row) : focused)
         is AngleComboBox { PreviewTextSearch: true, IsDropDownOpen: true };

   private bool CanEditText => DataContext is FilteringComboOptions { CanFilter: true };

   protected override void PrepareContainerForItemOverride(Control container, object item, int index) {
      base.PrepareContainerForItemOverride(container, item, index);
      if (CanEditText) container.SetCurrentValue(FocusableProperty, false);
      container.Classes.Set("preview-search-row", PreviewTextSearch);
   }

   protected override void ClearContainerForItemOverride(Control container) {
      if (container is ComboBoxItem) container.ClearValue(FocusableProperty);
      container.Classes.Remove("preview-search-row");
      base.ClearContainerForItemOverride(container);
   }

   protected override void OnPointerReleased(PointerReleasedEventArgs e) {
      if (!e.Handled && CanEditText && IsDropDownOpen && e.InitialPressMouseButton == MouseButton.Left &&
          GetContainerFromEventSource(e.Source) is ComboBoxItem row && IndexFromContainer(row) is int index && index >= 0) {
         ((FilteringComboOptions)DataContext).SelectedIndex = index;
         e.Handled = true;
      }
      base.OnPointerReleased(e);
   }

   protected override void OnTextInput(TextInputEventArgs e) {
      var preview = PreviewTextSearch && IsDropDownOpen;
      if (e.Handled || CanEditText || !IsTextSearchEnabled || string.IsNullOrEmpty(e.Text) ||
          (string.IsNullOrWhiteSpace(e.Text) && (!preview || searchPrefix.Length == 0))) {
         base.OnTextInput(e);
         return;
      }

      // Avalonia searches only realized rows. Look through the source while keeping
      // the popup virtualized, and let ComboBox scroll to the chosen row.
      var now = Environment.TickCount64;
      var prefix = now - lastSearchInput < 800 ? searchPrefix + e.Text : e.Text;
      lastSearchInput = now;
      int Find(string term) {
         for (int i = 0; i < ItemsView.Count; i++) {
            var container = ContainerFromIndex(i);
            var label = (container == null ? null : TextSearch.GetText(container)) ?? ItemsView[i]?.ToString();
            if (label?.StartsWith(term, StringComparison.OrdinalIgnoreCase) == true) return i;
         }
         return -1;
      }
      var match = Find(prefix);
      if (!preview && match < 0 && prefix != e.Text) {
         prefix = e.Text;
         match = Find(prefix);
      }
      searchPrefix = prefix;
      if (match >= 0) {
         if (preview) {
            ScrollIntoView(match);
            ContainerFromIndex(match)?.Focus(NavigationMethod.Directional);
         } else {
            SetCurrentValue(SelectedIndexProperty, match);
         }
      }
      e.Handled = true;
   }

   /// <summary>
   /// WPF wired these bindings in the DataContextChanged handler because a FilteringComboOptions
   /// drives the control entirely from its own properties - every call site just sets DataContext.
   /// Avalonia has no DataContextChanged event argument pair, so the old view model is tracked here.
   /// </summary>
   public AngleComboBox() {
      DataContextChanged += (sender, e) => UpdateFilterBindings();
      AttachedToVisualTree += (_, _) => { filterSubscriptionsAllowed = true; BindFilterObserver(); RestoreBoundSelection(); };
      DetachedFromVisualTree += (_, _) => { filterSubscriptionsAllowed = false; itemsGeneration++; BindFilterObserver(); };
      AddHandler(KeyDownEvent, KeyDownToViewModel, RoutingStrategies.Tunnel);
      DropDownOpened += (_, _) => {
         if (CanEditText && IsKeyboardFocusWithin) editableTextBox?.Focus();
      };
      PointerEntered += (sender, e) => UpdateOverflow();
   }

   private void BindFilterObserver() {
      if (subscribed != null) subscribed.PropertyChanged -= HandleVMTextChanged;
      var model = DataContext as FilteringComboOptions;
      subscribed = filterSubscriptionsAllowed ? model : null;
      Classes.Set("editable", model?.CanFilter ?? false);
      if (subscribed != null) subscribed.PropertyChanged += HandleVMTextChanged;
   }

   private void UpdateFilterBindings() {
      BindFilterObserver();
      if (DataContext is not FilteringComboOptions) return;
      Bind(ItemsSourceProperty, new Binding(nameof(FilteringComboOptions.FilteredOptions)));
      // Same guard the XAML selection bindings use: when this combo is unloaded its ItemsSource
      // detaches, SelectedIndex is coerced to -1, and a TwoWay binding would push that back.
      Bind(SelectedIndexProperty, new Binding(nameof(FilteringComboOptions.SelectedIndex), BindingMode.TwoWay) {
         Converter = IgnoreEmptySelectionConverter.Instance,
      });
      Bind(IsDropDownOpenProperty, new Binding(nameof(FilteringComboOptions.DropDownIsOpen), BindingMode.TwoWay));
      if (editableTextBox != null) {
         editableTextBox.Bind(TextBox.TextProperty, new Binding(nameof(FilteringComboOptions.DisplayText), BindingMode.TwoWay));
      }
   }

   protected override void OnApplyTemplate(TemplateAppliedEventArgs e) {
      base.OnApplyTemplate(e);
      editableTextBox = e.NameScope.Find<TextBox>("PART_EditableTextBox");
      if (editableTextBox != null && subscribed != null) {
         editableTextBox.Bind(TextBox.TextProperty, new Binding(nameof(FilteringComboOptions.DisplayText), BindingMode.TwoWay));
      }
   }

   private void HandleVMTextChanged(object sender, PropertyChangedEventArgs e) {
      if (e.PropertyName == nameof(FilteringComboOptions.CanFilter)) Classes.Set("editable", subscribed?.CanFilter ?? false);
      // Replacing ItemsSource temporarily coerces the control's selection to -1. The VM's
      // value can remain unchanged, so the binding alone need not publish it again.
      if (e.PropertyName == nameof(FilteringComboOptions.SelectedIndex)) {
         SetCurrentValue(SelectedIndexProperty, subscribed.SelectedIndex);
      }

   }

   /// WPF measured the editable text box's extent against its viewport; Avalonia exposes neither,
   /// so the comparison is the presenter's desired width against the space it was given.
   private void UpdateOverflow() {
      if (editableTextBox == null) return;
      HasOverflow = editableTextBox.DesiredSize.Width > editableTextBox.Bounds.Width;
   }

   private void KeyDownToViewModel(object sender, KeyEventArgs e) {
      if (PreviewTextSearch && IsDropDownOpen && e.Key is Key.Escape or Key.Enter) {
         var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
         var index = focused is ComboBoxItem row ? IndexFromContainer(row) : -1;
         SetCurrentValue(IsDropDownOpenProperty, false);
         Focus();
         if (e.Key == Key.Enter && index >= 0) SetCurrentValue(SelectedIndexProperty, index);
         e.Handled = true;
         return;
      }
      if (DataContext is FilteringComboOptions vm) {
         if (e.Key == Key.Up) vm.SelectUp();
         if (e.Key == Key.Down) vm.SelectDown();
         if (e.Key == Key.Enter) vm.SelectConfirm();
         if (e.Key == Key.Escape && vm.DropDownIsOpen) {
            vm.DropDownIsOpen = false;
            e.Handled = true;
         }
         if (e.Key.IsAny(Key.Up, Key.Down, Key.Enter)) e.Handled = true;
      }
      if (DataContext is not IndexComboBoxViewModel viewModel) return;
      if (e.Key == Key.Enter) viewModel.CompleteFilterInteraction();
   }
}
