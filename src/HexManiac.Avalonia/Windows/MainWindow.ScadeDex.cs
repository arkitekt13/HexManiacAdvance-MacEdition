using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using HavenSoft.HexManiac.AvaloniaUI.Project;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.ViewModels;

namespace HavenSoft.HexManiac.AvaloniaUI.Windows;

public partial class MainWindow {
   private readonly ConditionalWeakTable<IDataModel, object> dismissedScadeDexNotices = new();
   private NativeMenuItem scadeDexMenu;

   private void InitializeScadeDexNotice() {
      AddScadeDexButton.Click += AddScadeDexClick;
      DismissScadeDexButton.Click += DismissScadeDexNotice;
      var menu = NativeMenu.GetMenu(this);
      if (menu == null) return;
      scadeDexMenu = FindMenuItem(menu, "Add Regional Dex Table");
      var utilities = FindMenuItem(menu, "Utilities");
      if (utilities?.Menu != null) utilities.Menu.NeedsUpdate += (_, _) => RefreshScadeDexNotice();
   }

   private void RefreshScadeDexNotice() {
      var view = ScadeSource() as ViewPort;
      UpdateScadeDexNotice(view);
      if (view?.InitializationWorkload is { IsCompleted: false } pending) {
         _ = pending.ContinueWith(_ => Dispatcher.UIThread.Post(() => {
            if (ReferenceEquals(view, ScadeSource())) UpdateScadeDexNotice(view);
         }), TaskContinuationOptions.ExecuteSynchronously);
      }
   }

   private void UpdateScadeDexNotice(ViewPort view) {
      var available = ScadeDexMetadata.CanAdd(view);
      if (scadeDexMenu != null) scadeDexMenu.IsEnabled = available;
      ScadeDexNotice.IsVisible = available && !dismissedScadeDexNotices.TryGetValue(view.Model, out _);
   }

   private void DismissScadeDexNotice(object sender, EventArgs e) {
      if (ScadeSource() is ViewPort view) dismissedScadeDexNotices.GetOrCreateValue(view.Model);
      RefreshScadeDexNotice();
   }

   private void AddScadeDexClick(object sender, EventArgs e) {
      var view = ScadeSource() as ViewPort;
      if (!ScadeDexMetadata.CanAdd(view) || FileSystem == null) return;
      try {
         // Protect even a saved definition HMA could not apply, or one saved externally since opening.
         var saved = new StoredMetadata(FileSystem.MetadataFor(view.FullFileName) ?? Array.Empty<string>());
         if (saved.NamedAnchors.Any(anchor => string.Equals(anchor.Name, ScadeDexMetadata.AnchorName, StringComparison.OrdinalIgnoreCase))) {
            view.RaiseError("This project's TOML already defines the Regional Dex table. Reopen the project to load the saved definition.");
            dismissedScadeDexNotices.GetOrCreateValue(view.Model);
            return;
         }
         if (!ScadeDexMetadata.TryAdd(view)) {
            view.RaiseError("HMA could not add the Regional Dex table to this project.");
            return;
         }
         view.RaiseMessage("Regional Dex table added. Save the project to keep it in the TOML.");
      } catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or FormatException or OverflowException) {
         view.RaiseError("Could not read the project TOML: " + error.Message);
      } finally {
         RefreshScadeDexNotice();
      }
   }
}
