using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.Models.Runs;
using HavenSoft.HexManiac.Core.ViewModels.DataFormats;
using HavenSoft.HexManiac.Core.ViewModels.Tools;
using HavenSoft.HexManiac.Core.ViewModels.Visitors;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Input;

namespace HavenSoft.HexManiac.Core.ViewModels {
   public class DiffViewPort : ViewModelCore, IViewPort {
      public const int MaxInnerTabWidth = 32;
      private readonly IList<IChildViewPort> left, right;
      private readonly IViewPort leftSource, rightSource, tailSource;
      private readonly int leftWidth, rightWidth;
      private readonly int sharedLength, tailLength;
      private readonly List<int> startOfNextSegment;

      private HexElement[,] cell;

      public int ChildCount => left.Count + (tailLength > 0 ? 1 : 0);

      public DiffViewPort(IViewPort leftSource, IViewPort rightSource, IEnumerable<IChildViewPort> leftChildren, IEnumerable<IChildViewPort> rightChildren) {
         this.leftSource = leftSource;
         this.rightSource = rightSource;
         sharedLength = Math.Min(leftSource.Model.Count, rightSource.Model.Count);
         tailSource = leftSource.Model.Count > rightSource.Model.Count ? leftSource : rightSource;
         tailLength = tailSource.Model.Count - sharedLength;
         left = leftChildren.ToList();
         right = rightChildren.ToList();
         EqualizeScroll(left, right);
         Debug.Assert(left.Count == right.Count, "Diff views must have the same number of diff elements on each side!");

         // combine similar children
         for (int i = 0; i < left.Count - 1; i++) {
            if (CompositeChildViewPort.TryCombine(left[i], left[i + 1], out var leftResult) && CompositeChildViewPort.TryCombine(right[i], right[i + 1], out var rightResult)) {
               left[i] = leftResult;
               right[i] = rightResult;
               left.RemoveAt(i + 1);
               right.RemoveAt(i + 1);
               i -= 1;
            }
         }

         leftWidth = left.Count == 0 ? 16 : Math.Min(MaxInnerTabWidth, left.Max(child => child.Width));
         rightWidth = right.Count == 0 ? 16 : Math.Min(MaxInnerTabWidth, right.Max(child => child.Width));
         startOfNextSegment = new List<int>();
         startOfNextSegment.Add(0);
         for (int i = 0; i < Math.Min(left.Count, right.Count); i++) {
            startOfNextSegment.Add(startOfNextSegment[i] + 1 + Math.Max(left[i].Height, right[i].Height));
         }

         foreach (var child in left) child.RefreshHeaders();
         foreach (var child in right) child.RefreshHeaders();
      }

      public int LeftHeight(int index) => tailLength > 0 && index == left.Count ? (TailOnLeft ? TailRows : 0) : left[index].Height;
      public int RightHeight(int index) => tailLength > 0 && index == right.Count ? (TailOnLeft ? 0 : TailRows) : right[index].Height;

      private bool TailOnLeft => tailSource == leftSource;
      private int TailWidth => TailOnLeft ? leftWidth : rightWidth;
      private int TailRows => tailLength == 0 ? 0 : 1 + (tailLength - 1) / TailWidth;
      private int SharedRows => startOfNextSegment[startOfNextSegment.Count - 1];

      #region IViewPort

      public HexElement this[int x, int y] {
         get {
            if (x < 0 || y < 0 || x >= cell.GetLength(0) || y >= cell.GetLength(1)) return new HexElement(default, default, DataFormats.Undefined.Instance);
            return cell[x, y];
         }
      }

      public double ToolPanelWidth { get; set; } = 500;

      public string FileName => string.Empty;

      public string FullFileName => Name;

      public bool SpartanMode { get; set; }

      public int Width { get => leftWidth + rightWidth + 1; set { } }

      private int height;
      public int Height { get => height; set => Set(ref height, value, Refresh); }

      public bool AutoAdjustDataWidth { get; set; }
      public bool StretchData { get; set; }
      public bool AllowMultipleElementsPerLine { get; set; }
      public bool UseCustomHeaders { get; set; }

      public int MinimumScroll => 0;

      private int scrollValue;
      public int ScrollValue { get => scrollValue; set => Set(ref scrollValue, value.LimitToRange(MinimumScroll, MaximumScroll), Refresh); }

      public int MaximumScroll => SharedRows + TailRows - 1;

      public ObservableCollection<RowHeader> Headers { get; } = new ObservableCollection<RowHeader>();

      public ObservableCollection<ColumnHeaderRow> ColumnHeaders => null;

      public int DataOffset => 0;

      private StubCommand scrollCommand;
      public ICommand Scroll => StubCommand<Direction>(ref scrollCommand, ExecuteScroll);
      private void ExecuteScroll(Direction direction) {
         if (direction == Direction.Up) ScrollValue -= 1;
         if (direction == Direction.Down) ScrollValue += 1;
         if (direction == Direction.PageUp) ScrollValue -= height;
         if (direction == Direction.PageDown) ScrollValue += height;
      }

      public double Progress => 0;

      public bool UpdateInProgress => false;

      public string SelectedAddress { get => string.Empty; set { } }

      public string SelectedBytes => string.Empty;

      public string AnchorText { get; set; }

      public bool AnchorTextVisible => false;

      public IDataModel Model => null;

      public IDataModel ModelFor(Point p) {
         var (source, _) = GetSourceAt(p);
         return source?.Model;
      }

      public bool HasTools => false;

      public bool Base10Length { get; set; }

      public ChangeHistory<ModelDelta> ChangeHistory { get; }

      public IToolTrayViewModel Tools { get; } = new EmptyToolTray();

      public byte[] FindBytes {
         get { return left.FirstOrDefault()?.FindBytes; }
         set {
            foreach (var child in left.Concat(right)) child.FindBytes = value;
            NotifyPropertyChanged();
            Refresh();
         }
      }

      public string Name => leftSource.Name.Trim('*') + " -> " + rightSource.Name.Trim('*');
      public bool IsMetadataOnlyChange => false;
      public ICommand Save { get; } = new StubCommand();
      public ICommand SaveAs => null;
      public ICommand ExportBackup => null;
      public ICommand Undo => null;
      public ICommand Redo => null;
      public ICommand Copy => null;
      public ICommand DeepCopy => null;
      public ICommand Clear => null;
      public ICommand SelectAll => null;
      public ICommand Goto => null;
      public ICommand ResetAlignment => null;
      public ICommand Back => null;
      public ICommand Forward => null;
      private StubCommand close;
      public ICommand Close => StubCommand(ref close, () => Closed?.Invoke(this, EventArgs.Empty));
      public ICommand Diff => null;
      public ICommand DiffLeft => null;
      public ICommand DiffRight => null;
      public bool CanDuplicate => false;
      public void Duplicate() { }

      public event EventHandler PreviewScrollChanged;
      public event EventHandler<string> OnError;
      public event EventHandler<string> OnMessage;
      public event EventHandler ClearMessage;
      public event EventHandler Closed;
      public event EventHandler<TabChangeRequestedEventArgs> RequestTabChange;
      public event EventHandler<IDataModel> RequestCloseOtherViewports;
      public event EventHandler<Action> RequestDelayedWork;
      public event EventHandler RequestMenuClose;
      public event EventHandler<Direction> RequestDiff;
      public event EventHandler<CanDiffEventArgs> RequestCanDiff;
      event EventHandler<CanPatchEventArgs> ITabContent.RequestCanCreatePatch { add { } remove { } }
      event EventHandler<CanPatchEventArgs> ITabContent.RequestCreatePatch { add { } remove { } }
      public event PropertyChangedEventHandler PropertyChanged;
      public event NotifyCollectionChangedEventHandler CollectionChanged;
      event EventHandler ITabContent.RequestRefreshGotoShortcuts { add { } remove { } }

      public bool CanIpsPatchRight => false;
      public bool CanUpsPatchRight => false;
      public void IpsPatchRight() { }
      public void UpsPatchRight() { }

      public void ConsiderReload(IFileSystem fileSystem) => throw new NotImplementedException();

      public IChildViewPort CreateChildView(int startAddress, int endAddress) {
         throw new NotImplementedException();
      }

      public void ExpandSelection(int x, int y) {
         var (source, address) = GetSourceAt(new Point(x, y));
         if (source == null) return;
         RequestTabChange?.Invoke(this, new(source));
         source.Goto.Execute(address);
      }

      public IReadOnlyList<(int start, int end)> Find(string search, bool matchExactCase = false) => Array.Empty<(int, int)>();

      public bool CanFindFreeSpace => false;
      public void FindFreeSpace(IFileSystem fs) { }

      public void FindAllSources(int x, int y) { }

      public void FollowLink(int x, int y) { }

      public IReadOnlyList<IContextItem> GetContextMenuItems(Point point, IFileSystem fileSystem) {
         var (source, address) = GetSourceAt(point);
         if (source == null) return Array.Empty<IContextItem>();
         return new IContextItem[] { new ContextItem("Copy Address", arg => ((IFileSystem)arg).CopyText = address.ToAddress()) };
      }

      public bool IsSelected(Point point) {
         if (point.X < 0 || point.X >= Width || point.X == leftWidth || point.Y < 0 || point.Y >= Height) return false;
         if (point.Y + scrollValue >= SharedRows) return GetTailAddress(point.X, point.Y) >= 0;
         var (childIndex, childLine) = ConvertLine(point.Y);
         if (childIndex >= left.Count) return false;
         var child = point.X < leftWidth ? left[childIndex] : right[childIndex];
         var column = point.X < leftWidth ? point.X : point.X - leftWidth - 1;
         return column < child.Width && childLine < child.Height && AddressOf(child, column, childLine) < sharedLength &&
            child.IsSelected(new Point(column, childLine));
      }

      public bool IsTable(Point point) => false;

      private void Refresh(int unused) => FillCells();
      public void Refresh() => FillCells();

      public bool TryImport(LoadedFile file, IFileSystem fileSystem) => false;

      #endregion

      private void EqualizeScroll(IList<IChildViewPort> left, IList<IChildViewPort> right) {
         for (int i = 0; i < left.Count; i++) {
            var leftRun = left[i].Model.GetNextRun(left[i].DataOffset);
            var rightRun = right[i].Model.GetNextRun(right[i].DataOffset);
            var leftIsFormatted = leftRun.Start <= left[i].DataOffset && (leftRun is ITableRun || leftRun is IStreamRun);
            var rightIsFormatted = rightRun.Start <= right[i].DataOffset && (rightRun is ITableRun || rightRun is IStreamRun);
            if (!leftIsFormatted && rightIsFormatted) {
               EqualizeScroll(right[i], left[i]);
            } else {
               EqualizeScroll(left[i], right[i]);
            }
         }
      }

      private void EqualizeScroll(IChildViewPort example, IChildViewPort change) {
         while (change.DataOffset > example.DataOffset) change.Scroll.Execute(Direction.Left);
         while (change.DataOffset < example.DataOffset) change.Scroll.Execute(Direction.Right);
         change.AutoAdjustDataWidth = false;
         change.PreferredWidth = example.PreferredWidth;
         change.Width = example.Width;
         change.Height = example.Height;
      }

      private (int childIndex, int childLine) ConvertLine(int parentLine) {
         var scrollLine = parentLine + scrollValue;
         if (scrollLine < 0) return (0, scrollLine);
         int index = startOfNextSegment.BinarySearch(scrollLine);
         if (index >= 0) return (index, 0);
         index = ~index - 1;
         return (index, scrollLine - startOfNextSegment[index]);
      }

      private (IViewPort source, int address) GetSourceAt(Point point) {
         if (point.X < 0 || point.X >= Width || point.X == leftWidth || point.Y < 0 || point.Y >= Height) return default;
         if (point.Y + scrollValue >= SharedRows) {
            var address = GetTailAddress(point.X, point.Y);
            return address < 0 ? default : (tailSource, address);
         }
         var (index, line) = ConvertLine(point.Y);
         if (index >= left.Count) return default;
         var child = point.X < leftWidth ? left[index] : right[index];
         var column = point.X < leftWidth ? point.X : point.X - leftWidth - 1;
         var sharedAddress = AddressOf(child, column, line);
         if (column >= child.Width || line >= child.Height || sharedAddress >= sharedLength || child[column, line].Format is Undefined) return default;
         return (child.Parent, sharedAddress);
      }

      private static int AddressOf(IChildViewPort child, int column, int line) => child.DataOffset + child.Width * line + column;

      // Address the unpaired range on demand so the number of rendered rows stays bounded by the viewport.
      private int GetTailAddress(int x, int y) {
         var row = y + scrollValue - SharedRows;
         var column = TailOnLeft ? x : x - leftWidth - 1;
         if (row < 0 || row >= TailRows || column < 0 || column >= TailWidth) return -1;
         var offset = (long)row * TailWidth + column;
         var address = sharedLength + offset;
         return offset < tailLength && address < tailSource.Model.Count ? (int)address : -1;
      }

      private void FillCells() {
         Headers.Clear();
         if (Width < 0 || Height < 0) return;
         cell = new HexElement[Width, Height];
         var defaultCell = new HexElement(default, default, Undefined.Instance);

         var (childIndex, childLine) = ConvertLine(0);
         for (int y = 0; y < Height; y++) {
            if (y + scrollValue >= SharedRows) {
               for (int x = 0; x < Width; x++) {
                  var address = GetTailAddress(x, y);
                  cell[x, y] = address < 0 ? defaultCell : new HexElement(tailSource.Model[address], false, None.Instance);
               }
               var firstAddress = GetTailAddress(TailOnLeft ? 0 : leftWidth + 1, y);
               Headers.Add(firstAddress < 0 ? string.Empty : firstAddress.ToString("X6"));
               continue;
            }
            var childIsValid = childIndex < left.Count;
            for (int x = 0; x < leftWidth; x++) {
               cell[x, y] = childIsValid && AddressOf(left[childIndex], x, childLine) < sharedLength ? left[childIndex][x, childLine] : defaultCell;
            }
            cell[leftWidth, y] = defaultCell;
            for (int x = 0; x < rightWidth; x++) {
               cell[leftWidth + 1 + x, y] = childIsValid && AddressOf(right[childIndex], x, childLine) < sharedLength ? right[childIndex][x, childLine] : defaultCell;
            }

            var hasHeader = childIsValid && left[childIndex].Headers.Count > childLine && AddressOf(left[childIndex], 0, childLine) < sharedLength;
            Headers.Add(hasHeader ? left[childIndex].Headers[childLine] : string.Empty);
            childLine += 1;
            if (childIsValid && y + scrollValue == startOfNextSegment[childIndex + 1] - 1) {
               (childIndex, childLine) = (childIndex + 1, 0);
            }
         }
         CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
      }
   }
}
