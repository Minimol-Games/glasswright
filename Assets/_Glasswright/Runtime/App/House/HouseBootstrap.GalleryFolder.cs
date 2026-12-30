using System;
using System.Globalization;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App.House
{
    // E09 · a pasta da galeria: abre pela vaga da estante de pranchas. As regras são do GalleryFolder e do GalleryFlow; aqui só
    // se montam os textos e se leva o jogador à mesa ou à estante (HTML: T07, NV.galAbrir, NV.pastaVestir e NV.galLevar).
    public sealed partial class HouseBootstrap
    {
        [Header("Pasta da galeria (E09)")]
        [SerializeField] private GalleryFolderView _folderView;

        [Tooltip("Os textos, na ordem do GalleryFolderText.")]
        [SerializeField] private LocalizedString[] _folderTexts = new LocalizedString[0];

        [Tooltip("Os nomes dos vinte cortes, na ordem do GalleryFolder.Cuts.")]
        [SerializeField] private LocalizedString[] _folderCuts = new LocalizedString[0];

        private GalleryFolder _folder;
        private bool _folderNote;
        private IDisposable _folderLayer;

        /// <summary>A tela da pasta da galeria (para os testes).</summary>
        internal GalleryFolderView FolderScreen => _folderView;

        /// <summary>Abre a pasta, ou diz que ela ainda está vazia (HTML: NV.galAbrir).</summary>
        internal void OpenFolder()
        {
            if (_folderView == null || _folderView.Shown || Owner == null) return;
            var folder = new GalleryFolder(State, _content);
            if (folder.Design == null)
            {
                ShowPlain(Folder(GalleryFolderText.Empty));
                return;
            }
            _folder = folder;
            _folderNote = folder.ReadAdasNote();
            _folderLayer ??= Owner.Open(InputLayer.Paper);
            _folderView.Show(FolderContent(null), Reading.LastVia == InputVia.Gamepad, new GalleryFolderActions
            {
                SelectDesign = i => ChooseInFolder(() => _folder.SelectDesign(_folder.Designs[i])),
                SelectCut = i => ChooseInFolder(() => _folder.SelectCut(GalleryFolder.Cuts[i])),
                SelectSize = i => ChooseInFolder(() => _folder.SelectSize(_folder.Sizes[i].Size)),
                Main = TakeFromFolder,
                Leave = () => LeaveFolder(null),
            });
        }

        private void ChooseInFolder(Action choose)
        {
            choose();
            _folderView.Refresh(FolderContent(null));
        }

        // HTML: NV.galLevar.
        private void TakeFromFolder()
        {
            if (!_folder.CanTake) return;
            var value = _folder.Value;
            switch (_folder.Take())
            {
                case TakeResult.OnTable:
                    LeaveFolder(() => ShowTheBoard(TableStation, Folder(GalleryFolderText.OnTheTable, value)));
                    break;
                case TakeResult.ToRack:
                    LeaveFolder(() => ShowTheBoard(FolderStation, Folder(GalleryFolderText.OnTheRackWaiting)));
                    break;
                case TakeResult.OrderedGlassToRack:
                    LeaveFolder(() => ShowTheBoard(FolderStation, OnMonday(Folder(GalleryFolderText.OnTheRackOrdered))));
                    break;
                case TakeResult.Duplicate:
                    _folderView.Refresh(FolderContent(Folder(GalleryFolderText.Duplicate)));
                    break;
                default:
                    _folderView.Refresh(FolderContent(null));
                    break;
            }
        }

        private void ShowTheBoard(string station, string caption)
        {
            GoToTheStation(RoomIds.Workshop, station);
            RefreshMarker();
            ShowPlain(caption);
        }

        // A camada sai no quadro seguinte, para a tecla que fechou a tela não chegar à casa.
        private async void LeaveFolder(Action then)
        {
            if (_folder == null) return;
            _folder = null;
            _folderView.Close();
            then?.Invoke();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_folderView != null && _folderView.Shown) return;
            _folderLayer?.Dispose();
            _folderLayer = null;
        }

        // ---------- os textos ----------

        private GalleryFolderPage FolderContent(string message)
        {
            var f = _folder;
            var page = new GalleryFolderPage
            {
                Title = Folder(GalleryFolderText.Title),
                Subtitle = Folder(GalleryFolderText.Subtitle),
                AdasNote = _folderNote ? Folder(GalleryFolderText.AdasNote) : null,
                DesignName = StainedGlassName(f.Design),
                CutsHeading = Folder(GalleryFolderText.Cuts, f.OpenCuts),
                CutsStamp = Folder(GalleryFolderText.CutsStamp, GalleryFolder.FullGameCuts),
                CutsNote = Folder(GalleryFolderText.CutsNote),
                SizeHeading = Folder(GalleryFolderText.Size),
                GiantsHeading = Folder(GalleryFolderText.Giants),
                FixedSize = f.SizeIsFixed ? Folder(GalleryFolderText.FixedSize, f.Pieces) : null,
                MainButton = !f.CanTake ? null
                    : f.Glass == FolderGlass.CanOrder ? OnMonday(Folder(GalleryFolderText.Order, f.MissingCost))
                    : Folder(GalleryFolderText.Take),
                Message = message,
            };
            foreach (var id in f.Designs)
            {
                var sold = f.SoldOf(id);
                page.Designs.Add(new GalleryFolderDesign
                {
                    Picture = GlassPicture(id),
                    Name = StainedGlassName(id),
                    Sold = sold == 0 ? Folder(GalleryFolderText.NewToBath)
                        : sold == 1 ? Folder(GalleryFolderText.OneInBath) : Folder(GalleryFolderText.ManyInBath, sold),
                    Selected = id == f.Design,
                });
            }
            for (var i = 0; i < GalleryFolder.Cuts.Count; i++) page.Cuts.Add(FolderCut(i));
            foreach (var size in f.Sizes) page.Sizes.Add(FolderChip(size));
            AddFolderPrice(page);
            AddFolderGlass(page);
            return page;
        }

        private GalleryFolderCut FolderCut(int index)
        {
            var id = GalleryFolder.Cuts[index];
            var name = At(_folderCuts, index);
            var locked = _folder.LockOf(id);
            return new GalleryFolderCut
            {
                Id = id,
                Name = name,
                Open = locked == FolderCutLock.Open,
                Selected = id == _folder.Cut,
                Tip = locked == FolderCutLock.Open ? null
                    : Folder(locked == FolderCutLock.FullGame ? GalleryFolderText.CutFullGame : GalleryFolderText.CutTaught, name),
            };
        }

        private GalleryFolderSizeChip FolderChip(FolderSize size)
        {
            var pieces = size.Pieces.ToString("N0", LocalizationSettings.SelectedLocale?.Identifier.CultureInfo ?? CultureInfo.InvariantCulture);
            return new GalleryFolderSizeChip
            {
                Pieces = pieces,
                Price = size.Open ? Folder(size.Copy ? GalleryFolderText.CopyPrice : GalleryFolderText.Price, size.Value) : null,
                Open = size.Open,
                Selected = size.Size == _folder.Size,
                Giant = size.Giant,
                Tip = size.Open ? null
                    : size.SalesToOpen == FolderSize.FullGame ? Folder(GalleryFolderText.SizeFullGame, pieces)
                    : size.SalesToOpen == 1 ? Folder(GalleryFolderText.SizeOneSale, pieces)
                    : Folder(GalleryFolderText.SizeSales, pieces, size.SalesToOpen),
            };
        }

        // HTML: a parte de cima do gw-gpanel.
        private void AddFolderPrice(GalleryFolderPage page)
        {
            page.Pays = Folder(_folder.RackIsFull ? GalleryFolderText.RackFull : GalleryFolderText.Pays, _folder.Value);
            if (_folder.RackIsFull) return;
            if (_folder.Copy)
            {
                page.Extras.Add(Folder(GalleryFolderText.Copy));
                return;
            }
            if (_folder.Premiere) page.Extras.Add(Folder(GalleryFolderText.Premiere));
            if (_folder.CutBonus > 0) page.Extras.Add(Folder(GalleryFolderText.CutBonus, _folder.CutBonus));
        }

        // HTML: vidH.
        private void AddFolderGlass(GalleryFolderPage page)
        {
            var glass = _folder.Glass;
            if (glass == FolderGlass.NotCounted) return;
            var culture = LocalizationSettings.SelectedLocale?.Identifier.CultureInfo;
            var separator = culture != null ? culture.NumberFormat.NumberDecimalSeparator[0] : ',';
            page.GlassHeading = Folder(GalleryFolderText.Glass, At(_boardSizes, BoardShelf.SizeNameIndex(_folder.Pieces)),
                GlassRules.FormatSquareMeters(GalleryRules.Area(_folder.Pieces), separator));
            page.Glass = GlassList(_folder.Need);
            page.GlassEnough = glass == FolderGlass.Enough;
            page.GlassState = glass switch
            {
                FolderGlass.Enough => Folder(GalleryFolderText.GlassEnough),
                FolderGlass.BuyAtTheShop => Folder(GalleryFolderText.GlassBuy, GlassList(_folder.Missing)),
                FolderGlass.TooExpensive => Folder(GalleryFolderText.GlassExpensive, GlassList(_folder.Missing), _folder.MissingCost, State.Coins),
                _ => Folder(GalleryFolderText.GlassMissing, GlassList(_folder.Missing)),
            };
        }

        private string Folder(GalleryFolderText text, params object[] args) => At(_folderTexts, (int)text, args);
    }
}
