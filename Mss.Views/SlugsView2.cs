using DacQuest.DFX.Core;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.DataItems.Proxy;
using DacQuest.DFX.Core.Messaging;
using DacQuest.DFX.Core.Strings;
using DacQuest.DFX.Core.SystemEvents;
using DacQuest.DFX.SnapInViews;
using Mss.Collections;
using Mss.Common;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mss.Views
{
    /// <summary>
    /// SlugsView with the StorageRackView look and feel. Functionality is unchanged from SlugsView:
    /// same proxies, messages, parameters (SlugsViewParameterSetWrapper), buttons and enable rules.
    ///
    /// Layout: one card per slug (title, Load, Trailer and the Abort / Close-Reopen / Accept buttons
    /// in the card header, Upper grid above Lower grid), and a Legend card on the right that replaces
    /// SlugsView's "Status Legend" dropdown. Colors are LoadItem.GetLoadStatusColors.
    /// </summary>
    public partial class SlugsView2 : XSnapInView
    {
        private const int CanvasPadding = 16;
        private const int CardGap = 16;
        private const int CardPadding = 12;
        private const int CardHeaderHeight = 44;
        private const int LevelGap = 10;
        private const int LegendWidth = 200;
        private const int LegendRowHeight = 24;
        private const int MaximumRowHeight = 56;
        private const int MinimumButtonWidth = 132;
        private const int ButtonHeight = 32;
        private const int ButtonGap = 6;

        private SlugsViewParameterSetWrapper _parameters;
        private SystemSettingsProxy _systemSettingsProxy = null;
        private SlugProxy _slugAProxy = null;
        private SlugProxy _slugBProxy = null;
        private bool _showAbortLoadButtons = false;
        private bool _showCloseReopenLoadButtons = false;
        private bool _showAcceptLoadButtons = false;
        private bool _canCloseA = false;
        private bool _canReopenA = false;
        private bool _canCloseB = false;
        private bool _canReopenB = false;
        private string _trailerANumber = Constant.NoTrailerNumber;
        private string _trailerBNumber = Constant.NoTrailerNumber;

        // Text painted in the slug card headers (SlugsView used Labels for these).
        private string _slugATitle = SlugLetter.A.SlugDisplayName();
        private string _slugBTitle = SlugLetter.B.SlugDisplayName();
        private string _loadANumberText = string.Empty;
        private string _loadBNumberText = string.Empty;

        private Rectangle _slugACardBounds;
        private Rectangle _slugBCardBounds;
        private Rectangle _legendCardBounds;

        private readonly Font _titleFont = new Font("Segoe UI Semibold", 14F);
        private readonly Font _valueFont = new Font("Segoe UI Semibold", 12F);
        private readonly Font _labelFont = new Font("Segoe UI", 9F);
        private readonly Font _legendTitleFont = new Font("Segoe UI Semibold", 11F);
        private readonly Font _legendFont = new Font("Segoe UI", 8.25F);

        private readonly Font _buttonFont = new Font("Segoe UI Semibold", 9F);
        private int _buttonWidth = MinimumButtonWidth;   // widened in _StyleCardButtons to fit the longest caption

        public SlugsView2()
        {
            InitializeComponent();
            _StyleCardButtons();
        }

        /// <summary>
        /// The six card-header buttons are CardButtons (rounded, owner-drawn); they share one font.
        /// </summary>
        private void _StyleCardButtons()
        {
            foreach (CardButton button in new[] {
                _btnAbortLoadA, _btnCloseReopenLoadA, _btnAcceptLoadA,
                _btnAbortLoadB, _btnCloseReopenLoadB, _btnAcceptLoadB })
            {
                button.Font = _buttonFont;
                button.SurfaceColor = StorageRackPalette.Card;
                button.Padding = new Padding(8, 0, 8, 0);
            }

            // Every caption the buttons can show (Close/Reopen switches at run time), measured at
            // screen DPI so a scaled display does not cut them off.
            int imageWidth = _btnCloseReopenLoadA.Image?.Width ?? 0;
            foreach (string caption in new[] {
                "Abort Load A", "Close Load A", "Reopen Load A", "Accept Load A",
                "Abort Load B", "Close Load B", "Reopen Load B", "Accept Load B" })
            {
                int width = StorageRackPalette.MeasureTextWidth(caption, _buttonFont, TextFormatFlags.NoPadding)
                    + imageWidth + 6 + 16 + 4;   // image, gap, padding, spare
                _buttonWidth = Math.Max(_buttonWidth, width);
            }
        }

        #region XSnapInView

        protected override void OpenView()
        {
            XProxyCache.Acquire(Constant.SystemSettingsName, out _systemSettingsProxy);
            _systemSettingsProxy.DataItemChanged += _SystemSettings_DataItemChanged;

            XProxyCache.Acquire(Constant.SlugAName, out _slugAProxy);
            _slugAGridUpper.Initialize(
                SlugLetter.A,
                Levels.Upper,
                _parameters.AllowReprintLabel,
                _parameters.AllowEditItem,
                _parameters.AllowRollback,
                false,
                _parameters.ShowShortages,
                _parameters.FlashGridCellTimeoutSeconds);
            _slugAGridLower.Initialize(
                SlugLetter.A,
                Levels.Lower,
                _parameters.AllowReprintLabel,
                _parameters.AllowEditItem,
                _parameters.AllowRollback,
                false,
                _parameters.ShowShortages,
                _parameters.FlashGridCellTimeoutSeconds);

            XProxyCache.Acquire(Constant.SlugBName, out _slugBProxy);
            _slugBGridUpper.Initialize(
                SlugLetter.B,
                Levels.Upper,
                _parameters.AllowReprintLabel,
                _parameters.AllowEditItem,
                _parameters.AllowRollback,
                false,
                _parameters.ShowShortages,
                _parameters.FlashGridCellTimeoutSeconds);
            _slugBGridLower.Initialize(
                SlugLetter.B,
                Levels.Lower,
                _parameters.AllowReprintLabel,
                _parameters.AllowEditItem,
                _parameters.AllowRollback,
                false,
                _parameters.ShowShortages,
                _parameters.FlashGridCellTimeoutSeconds);

            _slugATitle = SlugLetter.A.SlugDisplayName();
            _slugBTitle = SlugLetter.B.SlugDisplayName();

            _slugAProxy.DataItemChanged += _SlugA_DataItemChanged;
            _slugAProxy.CollectionRefreshed += _SlugA_CollectionRefreshed;

            _slugBProxy.DataItemChanged += _SlugB_DataItemChanged;
            _slugBProxy.CollectionRefreshed += _SlugB_CollectionRefreshed;

            _ApplyButtonVisibility();

            _UpdateAbortLoadButtons();
            _UpdateCloseReopenLoadButtons();
            _UpdateAcceptLoadButtons();
            _UpdateLoadNumbers();

            XMessaging.Publish(
                TrailerNumberMessageData.TrailerNumberRequestMessageTopicName,
                XMessageScopes.All);
        }

        protected override void AutoSubscribe()
        {
            Subscribe(
                TrailerNumberMessageData.TrailerNumberMessageTopicName,
                _TrailerNumber_OnMessage,
                XMessageScopes.All);
        }

        private void _TrailerNumber_OnMessage(object sender, XMessageEventArgs e)
        {
            TrailerNumberMessageData md = (TrailerNumberMessageData)e.MessageData;
            if (md.SlugLetter == SlugLetter.A)
            {
                _trailerANumber = md.TrailerNumber;
            }
            else if (md.SlugLetter == SlugLetter.B)
            {
                _trailerBNumber = md.TrailerNumber;
            }
            _HeaderTextChanged();
            _UpdateAcceptLoadButtons();
        }

        protected override void ProcessParameters(XConfigurationParameterSet parameters)
        {
            base.ProcessParameters(parameters);
            _parameters = (SlugsViewParameterSetWrapper)parameters;
        }

        public override bool ViewClosing(bool force)
        {
            if (!force)
            {
                // Check for edits. If so,
                // ask user to save/not save/cancel
                // and return accordingly
            }
            _slugAGridUpper.Dispose();
            _slugAGridLower.Dispose();
            _slugBGridUpper.Dispose();
            _slugBGridLower.Dispose();
            if (_systemSettingsProxy != null)
            {
                _systemSettingsProxy.DataItemChanged -= _SystemSettings_DataItemChanged;
                XProxyCache.Release(_systemSettingsProxy);
                _systemSettingsProxy = null;
            }
            if (_slugAProxy != null)
            {
                _slugAProxy.DataItemChanged -= _SlugA_DataItemChanged;
                _slugAProxy.CollectionRefreshed -= _SlugA_CollectionRefreshed;
                XProxyCache.Release(_slugAProxy);
                _slugAProxy = null;
            }
            if (_slugBProxy != null)
            {
                _slugBProxy.DataItemChanged -= _SlugB_DataItemChanged;
                _slugBProxy.CollectionRefreshed -= _SlugB_CollectionRefreshed;
                XProxyCache.Release(_slugBProxy);
                _slugBProxy = null;
            }
            return true;
        }

        #endregion

        #region Slug state (unchanged from SlugsView)

        private bool _IsSlugEnabled(SlugLetter slugLetter)
        {
            return slugLetter != SlugLetter.None
                && (slugLetter == SlugLetter.A
                    ? _systemSettingsProxy.SlugAEnabled
                    : _systemSettingsProxy.SlugBEnabled);
        }

        private bool _IsSlugCleared(SlugLetter slugLetter)
        {
            return slugLetter != SlugLetter.None
                && (slugLetter == SlugLetter.A
                    ? _slugAProxy.Cleared
                    : _slugBProxy.Cleared);
        }

        private bool _CanReleaseToSlug(SlugLetter slugLetter)
            => _IsSlugEnabled(slugLetter) && _IsSlugCleared(slugLetter);

        private void _SystemSettings_DataItemChanged(object sender, XDataItemChangedEventArgs eventArgs)
        {
            _UpdateLoadNumbers();
        }

        private void _UpdateLoadNumbers()
        {
            _loadANumberText = _slugAProxy.Cleared
                ? string.Empty
                : _systemSettingsProxy.SlugALoadNumber.ToString();

            _loadBNumberText = _slugBProxy.Cleared
                ? string.Empty
                : _systemSettingsProxy.SlugBLoadNumber.ToString();

            _HeaderTextChanged();
        }

        /// <summary>
        /// A longer load or trailer number can need wider cards so the header buttons don't cover it.
        /// </summary>
        private void _HeaderTextChanged()
        {
            _ScrollHost_Resize(this, EventArgs.Empty);
            _LayoutCanvas();
            _canvas.Invalidate();
        }

        private void _SlugA_DataItemChanged(object sender, XDataItemChangedEventArgs eventArgs)
        {
            _UpdateAbortLoadButtons();
            _UpdateCloseReopenLoadButtons();
            _UpdateAcceptLoadButtons();
            _UpdateLoadNumbers();
            _UpdateLoadReleaseButton();
        }

        private void _SlugA_CollectionRefreshed(object sender, EventArgs eventArgs)
        {
            _UpdateAbortLoadButtons();
            _UpdateCloseReopenLoadButtons();
            _UpdateAcceptLoadButtons();
            _UpdateLoadNumbers();
            _UpdateLoadReleaseButton();
        }

        private void _SlugB_DataItemChanged(object sender, XDataItemChangedEventArgs eventArgs)
        {
            _UpdateAbortLoadButtons();
            _UpdateCloseReopenLoadButtons();
            _UpdateAcceptLoadButtons();
            _UpdateLoadNumbers();
            _UpdateLoadReleaseButton();
        }

        private void _SlugB_CollectionRefreshed(object sender, EventArgs eventArgs)
        {
            _UpdateAbortLoadButtons();
            _UpdateCloseReopenLoadButtons();
            _UpdateAcceptLoadButtons();
            _UpdateLoadNumbers();
            _UpdateLoadReleaseButton();
        }

        private void _ApplyButtonVisibility()
        {
            _showAbortLoadButtons = _parameters.AllowAbortLoad;
            _btnAbortLoadA.Visible = _showAbortLoadButtons;
            _btnAbortLoadB.Visible = _showAbortLoadButtons;

            _showCloseReopenLoadButtons = _parameters.AllowCloseReopenLoad;
            _btnCloseReopenLoadA.Visible = _showCloseReopenLoadButtons;
            _btnCloseReopenLoadB.Visible = _showCloseReopenLoadButtons;

            _showAcceptLoadButtons = _parameters.AllowAcceptLoad;
            _btnAcceptLoadA.Visible = _showAcceptLoadButtons;
            _btnAcceptLoadB.Visible = _showAcceptLoadButtons;

            _navigatorBtnReleaseBroadcast.Visible = _parameters.AllowReleaseBroadcast;

            _ScrollHost_Resize(this, EventArgs.Empty);   // the minimum width depends on the buttons
            _LayoutCanvas();
        }

        private void _UpdateAbortLoadButtons()
        {
            if (!_showAbortLoadButtons)
            {
                return;
            }
            _btnAbortLoadA.Enabled = !_slugAProxy.Cleared;
            _btnAbortLoadB.Enabled = !_slugBProxy.Cleared;
        }

        private void _UpdateCloseReopenLoadButtons()
        {
            if (!_showCloseReopenLoadButtons)
            {
                return;
            }
            _canCloseA = _slugAProxy.CanCloseLoad;
            _canReopenA = _slugAProxy.CanReopenLoad;

            if (_canReopenA)
            {
                _btnCloseReopenLoadA.Text = "Reopen Load A";
                _btnCloseReopenLoadA.Image = Properties.Resources.GreenPlus24;
            }
            else
            {
                _btnCloseReopenLoadA.Text = "Close Load A";
                _btnCloseReopenLoadA.Image = Properties.Resources.RedMinus24;
            }
            _btnCloseReopenLoadA.Enabled = _canCloseA || _canReopenA;

            _canCloseB = _slugBProxy.CanCloseLoad;
            _canReopenB = _slugBProxy.CanReopenLoad;

            if (_canReopenB)
            {
                _btnCloseReopenLoadB.Text = "Reopen Load B";
                _btnCloseReopenLoadB.Image = Properties.Resources.GreenPlus24;
            }
            else
            {
                _btnCloseReopenLoadB.Text = "Close Load B";
                _btnCloseReopenLoadB.Image = Properties.Resources.RedMinus24;
            }
            _btnCloseReopenLoadB.Enabled = _canCloseB || _canReopenB;
        }

        private void _UpdateAcceptLoadButtons()
        {
            if (!_showAcceptLoadButtons)
            {
                return;
            }

            bool acceptLoadA = _slugAProxy.Completed && _trailerANumber.ValidTrailerNumber();
            bool acceptLoadB = _slugBProxy.Completed && _trailerBNumber.ValidTrailerNumber();

            _btnAcceptLoadA.Enabled = acceptLoadA;
            _btnAcceptLoadB.Enabled = acceptLoadB;
        }

        private void _UpdateLoadReleaseButton()
        {
            if (!_parameters.AllowReleaseBroadcast)
            {
                return;
            }
            _navigatorBtnReleaseBroadcast.Enabled = _slugAProxy.Cleared || _slugBProxy.Cleared;
        }

        #endregion

        #region Button handlers (unchanged from SlugsView)

        private void _BtnAcceptLoadA_Click(object sender, EventArgs e)
        {
            if (!_slugAProxy.Completed || !_trailerANumber.ValidTrailerNumber())
            {
                _btnAcceptLoadA.Enabled = false;
                return;
            }
            _AcceptLoad(_slugAProxy.SlugLetter);
        }

        private void _BtnAcceptLoadB_Click(object sender, EventArgs e)
        {
            if (!_slugBProxy.Completed || !_trailerBNumber.ValidTrailerNumber())
            {
                _btnAcceptLoadB.Enabled = false;
                return;
            }
            _AcceptLoad(_slugBProxy.SlugLetter);
        }

        private void _BtnAbortLoadA_Click(object sender, EventArgs e)
        {
            _AbortLoad(_slugAProxy.SlugLetter);
        }

        private void _BtnAbortLoadB_Click(object sender, EventArgs e)
        {
            _AbortLoad(_slugBProxy.SlugLetter);
        }

        private void _NavigatorBtnRefreshItem_Click(object sender, EventArgs e)
        {
            // This will refresh the Load Proxy Items
            // which will in turn update the two grids.
            try
            {
                ParentForm.Cursor = Cursors.WaitCursor;
                XMessaging.Publish(
                    Constant.CalculateShortagesMessageTopicName,
                    XMessageScopes.All);
                _slugAProxy.Refresh();
                _slugBProxy.Refresh();
            }
            finally
            {
                ParentForm.Cursor = Cursors.Default;
            }
        }

        private void _AcceptLoad(SlugLetter slugLetter)
        {
            AcceptLoadConfirmationDlg dialog = new AcceptLoadConfirmationDlg(slugLetter);
            if (dialog.ShowDialog(this) == DialogResult.Yes)
            {
                ParentForm.Cursor = Cursors.WaitCursor;
                AcceptLoadMessageData responseMessageData;
                try
                {
                    if (!XMessaging.SyncPublish(
                        out responseMessageData,
                        20000,
                        AcceptLoadMessageData.AcceptLoadMessageTopic,
                        new AcceptLoadMessageData(
                            slugLetter,
                            XSystemEvent.Create(
                                ViewName,
                                XSystemEventLevel.Manual,
                                $"Slug {slugLetter.ToText()} Load Accepted.")),
                        XMessageScopes.All,
                        this))
                    {
                        string message = $"Request to ACCEPT the Load on Slug {slugLetter.ToText()} has timed out. The operation may still have completed correctly.";
                        XSystemEvent.Publish(
                            ViewName,
                            XSystemEventLevel.Error,
                            message);
                        MessageBox.Show(
                            this,
                            message,
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                }
                finally
                {
                    ParentForm.Cursor = Cursors.Default;
                }
                if (!responseMessageData.Error.IsNullOrWhiteSpace())
                {
                    _ = MessageBox.Show(
                        this,
                        responseMessageData.Error,
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void _AbortLoad(SlugLetter slugLetter)
        {
            string slugDisplayName = slugLetter.SlugDisplayName();
            AbortLoadConfirmationDlg dialog = new AbortLoadConfirmationDlg(slugDisplayName);
            if (dialog.ShowDialog(this) == DialogResult.Yes)
            {
                ParentForm.Cursor = Cursors.WaitCursor;
                AbortLoadMessageData responseMessageData;
                try
                {
                    if (!XMessaging.SyncPublish(
                        out responseMessageData,
                        20000,
                        AbortLoadMessageData.AbortLoadMessageTopic,
                        new AbortLoadMessageData(
                            slugLetter,
                            dialog.RecoverBroadcast,
                            XSystemEvent.Create(
                                ViewName,
                                XSystemEventLevel.Manual,
                                $"{slugDisplayName} Aborted.")),
                        XMessageScopes.All,
                        this))
                    {
                        string message = $"Request to abort {slugDisplayName} has timed out. The operation may still have completed correctly.";
                        XSystemEvent.Publish(
                            ViewName,
                            XSystemEventLevel.Error,
                            message);
                        MessageBox.Show(
                            this,
                            message,
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                }
                finally
                {
                    ParentForm.Cursor = Cursors.Default;
                }
                if (!string.IsNullOrWhiteSpace(responseMessageData.Error))
                {
                    MessageBox.Show(
                        this,
                        responseMessageData.Error,
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            dialog.Dispose();
        }

        private void _NavigatorBtnReleaseBroadcast_Click(object sender, EventArgs e)
        {

        }

        private void _BtnCloseReopenLoadA_Click(object sender, EventArgs e)
        {
            _CloseLoad(_slugAProxy, _canReopenA);
        }

        private void _BtnCloseReopenLoadB_Click(object sender, EventArgs e)
        {
            _CloseLoad(_slugBProxy, _canReopenB);
        }

        private void _CloseLoad(SlugProxy slugProxy, bool reopenLoad)
        {
            CloseLoadConfirmationForm form = new CloseLoadConfirmationForm(
                slugProxy.SlugLetter,
                reopenLoad);
            if (form.ShowDialog(this) == DialogResult.Yes)
            {
                ParentForm.Cursor = Cursors.WaitCursor;
                CloseLoadMessageData responseMessageData;
                try
                {
                    string systemEventMessage = reopenLoad
                        ? $"The Load on {slugProxy.SlugLetter.SlugDisplayName()} was REOPENED. Additional Broadcast records can be released to this load."
                        : $"The Load on {slugProxy.SlugLetter.SlugDisplayName()} was CLOSED. No more Broadcast records can be released to this load.";
                    if (!XMessaging.SyncPublish(
                        out responseMessageData,
                        20000,
                        CloseLoadMessageData.CloseLoadMessageTopic,
                        new CloseLoadMessageData(
                            slugProxy.SlugLetter,
                            reopenLoad,
                            XSystemEvent.Create(
                                ViewName,
                                XSystemEventLevel.Manual,
                                systemEventMessage)),
                        XMessageScopes.All,
                        this))
                    {
                        string action = reopenLoad
                            ? $"REOPEN"
                            : $"CLOSE";
                        string error = $"Request to {action} the Load on {slugProxy.SlugLetter.SlugDisplayName()} has timed out. The operation may still have completed correctly.";
                        XSystemEvent.Publish(
                            ViewName,
                            XSystemEventLevel.Error,
                            error);
                        _ = MessageBox.Show(
                            this,
                            error,
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return;
                    }
                }
                finally
                {
                    ParentForm.Cursor = Cursors.Default;
                }
                if (!string.IsNullOrWhiteSpace(responseMessageData.Error))
                {
                    _ = MessageBox.Show(
                        this,
                        responseMessageData.Error,
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            form.Dispose();
        }

        #endregion

        #region Layout

        private int _GetRowHeightForCardHeight(int cardHeight)
            => (cardHeight - (2 * CardPadding) - CardHeaderHeight - LevelGap - (2 * SlugGrid2.HeaderRowHeight))
                / (2 * (Constant.LoadSize / 6));

        /// <summary>
        /// Smallest canvas height that still shows every row at SlugGrid2.MinimumRowHeight;
        /// below it the view scrolls instead of shrinking.
        /// </summary>
        private static int _GetMinimumCanvasHeight()
            => (2 * CanvasPadding)
                + (2 * CardPadding)
                + CardHeaderHeight
                + LevelGap
                + (2 * (SlugGrid2.HeaderRowHeight + ((Constant.LoadSize / 6) * SlugGrid2.MinimumRowHeight)));

        /// <summary>
        /// Smallest canvas width that still shows every lane at SlugGrid2.MinimumLaneWidth (the
        /// whole top line of text); below it the view scrolls sideways instead of clipping text.
        /// </summary>
        private int _GetMinimumCanvasWidth()
            => (2 * CanvasPadding)
                + (2 * ((2 * CardPadding) + SlugGrid2.HeaderColumnWidth + (3 * _GetMinimumLaneWidth())))
                + (2 * CardGap)
                + LegendWidth;

        /// <summary>
        /// Narrowest lane that keeps both the cell text (SlugGrid2.MinimumLaneWidth) and the card
        /// header (title, Load, Trailer and the visible buttons) from being cut off.
        /// </summary>
        private int _GetMinimumLaneWidth()
        {
            int headerWidth = Math.Max(
                _GetMinimumHeaderWidth(_slugATitle, _loadANumberText, _trailerANumber),
                _GetMinimumHeaderWidth(_slugBTitle, _loadBNumberText, _trailerBNumber));
            int laneWidthForHeader = (headerWidth - SlugGrid2.HeaderColumnWidth + 2) / 3;
            return Math.Max(SlugGrid2.MinimumLaneWidth, laneWidthForHeader);
        }

        /// <summary>
        /// Width the header text and buttons need inside a card (CardPadding excluded), measured
        /// from the current load and trailer numbers. Matches _PaintSlugHeader's text and spacing.
        /// Buttons are counted from the _show… flags (Control.Visible reads false until the view is shown).
        /// </summary>
        private int _GetMinimumHeaderWidth(string title, string loadNumber, string trailerNumber)
        {
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            int textWidth = StorageRackPalette.MeasureTextWidth(title, _titleFont, flags) + 24
                + StorageRackPalette.MeasureTextWidth("Load", _labelFont, flags) + 6
                + StorageRackPalette.MeasureTextWidth(loadNumber.Length > 0 ? loadNumber : "—", _valueFont, flags) + 22
                + StorageRackPalette.MeasureTextWidth("Trailer", _labelFont, flags) + 6
                + StorageRackPalette.MeasureTextWidth(trailerNumber, _valueFont, flags);

            int visibleButtons = (_showAbortLoadButtons ? 1 : 0)
                + (_showCloseReopenLoadButtons ? 1 : 0)
                + (_showAcceptLoadButtons ? 1 : 0);
            int buttonsWidth = visibleButtons == 0
                ? 0
                : (visibleButtons * _buttonWidth) + ((visibleButtons - 1) * ButtonGap) + 12;
            return textWidth + buttonsWidth;
        }

        private void _ScrollHost_Resize(object sender, EventArgs e)
        {
            Size client = _scrollHost.ClientSize;
            _canvas.Size = new Size(
                Math.Max(client.Width, _GetMinimumCanvasWidth()),
                Math.Max(client.Height, _GetMinimumCanvasHeight()));
        }

        private void _Canvas_Resize(object sender, EventArgs e) => _LayoutCanvas();

        private void _LayoutCanvas()
        {
            if (_slugAGridUpper.ColumnsCount == 0)
            {
                return;
            }
            Size client = _canvas.ClientSize;

            int slugAreaWidth = client.Width - (2 * CanvasPadding) - CardGap - LegendWidth;
            int cardWidth = (slugAreaWidth - CardGap) / 2;
            int laneWidth = Math.Max(
                _GetMinimumLaneWidth(),
                (cardWidth - (2 * CardPadding) - SlugGrid2.HeaderColumnWidth) / 3);

            int rowHeight = Math.Max(
                SlugGrid2.MinimumRowHeight,
                Math.Min(MaximumRowHeight, _GetRowHeightForCardHeight(client.Height - (2 * CanvasPadding))));

            Size gridSize = _slugAGridUpper.ApplyCellSize(laneWidth, rowHeight);
            _slugAGridLower.ApplyCellSize(laneWidth, rowHeight);
            _slugBGridUpper.ApplyCellSize(laneWidth, rowHeight);
            _slugBGridLower.ApplyCellSize(laneWidth, rowHeight);

            cardWidth = gridSize.Width + (2 * CardPadding);
            int cardHeight = (2 * CardPadding) + CardHeaderHeight + (2 * gridSize.Height) + LevelGap;

            _slugACardBounds = new Rectangle(CanvasPadding, CanvasPadding, cardWidth, cardHeight);
            _slugBCardBounds = new Rectangle(_slugACardBounds.Right + CardGap, CanvasPadding, cardWidth, cardHeight);
            _legendCardBounds = new Rectangle(_slugBCardBounds.Right + CardGap, CanvasPadding, LegendWidth, cardHeight);

            _PlaceGrids(_slugACardBounds, _slugAGridUpper, _slugAGridLower, gridSize);
            _PlaceGrids(_slugBCardBounds, _slugBGridUpper, _slugBGridLower, gridSize);
            _PlaceButtons(_slugACardBounds, _btnAbortLoadA, _btnCloseReopenLoadA, _btnAcceptLoadA);
            _PlaceButtons(_slugBCardBounds, _btnAbortLoadB, _btnCloseReopenLoadB, _btnAcceptLoadB);

            _canvas.Invalidate();
        }

        private static void _PlaceGrids(Rectangle card, SlugGrid2 upper, SlugGrid2 lower, Size gridSize)
        {
            int left = card.Left + CardPadding;
            int top = card.Top + CardPadding + CardHeaderHeight;
            upper.Bounds = new Rectangle(left, top, gridSize.Width, gridSize.Height);
            lower.Bounds = new Rectangle(left, top + gridSize.Height + LevelGap, gridSize.Width, gridSize.Height);
        }

        /// <summary>
        /// Right-aligns the visible buttons in the card header, in SlugsView's order:
        /// Abort, Close/Reopen, Accept.
        /// </summary>
        private void _PlaceButtons(Rectangle card, Button abort, Button closeReopen, Button accept)
        {
            int right = card.Right - CardPadding;
            int top = card.Top + CardPadding + ((CardHeaderHeight - ButtonHeight) / 2) - 4;
            foreach (Button button in new[] { accept, closeReopen, abort })
            {
                if (!button.Visible)
                {
                    continue;
                }
                button.Bounds = new Rectangle(right - _buttonWidth, top, _buttonWidth, ButtonHeight);
                right -= _buttonWidth + ButtonGap;
            }
        }

        #endregion

        #region Painting

        private void _Canvas_Paint(object sender, PaintEventArgs e)
        {
            if (_slugACardBounds.IsEmpty)
            {
                return;
            }
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            _PaintCard(graphics, _slugACardBounds);
            _PaintCard(graphics, _slugBCardBounds);
            _PaintCard(graphics, _legendCardBounds);
            _PaintSlugHeader(graphics, _slugACardBounds, _slugATitle, _loadANumberText, _trailerANumber);
            _PaintSlugHeader(graphics, _slugBCardBounds, _slugBTitle, _loadBNumberText, _trailerBNumber);
            _PaintLegend(graphics, _legendCardBounds);
        }

        private void _PaintSlugHeader(Graphics graphics, Rectangle card, string title, string loadNumber, string trailerNumber)
        {
            int x = card.Left + CardPadding;
            Rectangle row = new Rectangle(x, card.Top + CardPadding, card.Width - (2 * CardPadding), CardHeaderHeight - 8);

            x = _DrawInline(graphics, title, _titleFont, StorageRackPalette.TextPrimary, x, row) + 24;
            x = _DrawInline(graphics, "Load", _labelFont, StorageRackPalette.TextMuted, x, row) + 6;
            x = _DrawInline(graphics, loadNumber.Length > 0 ? loadNumber : "—", _valueFont, StorageRackPalette.TextPrimary, x, row) + 22;
            x = _DrawInline(graphics, "Trailer", _labelFont, StorageRackPalette.TextMuted, x, row) + 6;
            _DrawInline(graphics, trailerNumber, _valueFont, StorageRackPalette.TextPrimary, x, row);
        }

        /// <summary>
        /// Draws text vertically centered in <paramref name="row"/> starting at <paramref name="x"/>;
        /// returns the x just past it.
        /// </summary>
        private static int _DrawInline(Graphics graphics, string text, Font font, Color color, int x, Rectangle row)
        {
            Size size = TextRenderer.MeasureText(graphics, text, font, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(
                graphics,
                text,
                font,
                new Rectangle(x, row.Top, size.Width + 2, row.Height),
                color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            return x + size.Width;
        }

        /// <summary>
        /// Same entries, order and colors as SlugsView's "Status Legend" dropdown, plus the
        /// shortage marking when ShowShortages is on.
        /// </summary>
        private void _PaintLegend(Graphics graphics, Rectangle card)
        {
            int x = card.Left + CardPadding;
            int width = card.Width - (2 * CardPadding);
            int y = card.Top + CardPadding;
            TextRenderer.DrawText(
                graphics,
                "Status Legend",
                _legendTitleFont,
                new Rectangle(x, y, width, 24),
                StorageRackPalette.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            y += 34;

            LoadItemStatus[] statuses =
            {
                LoadItemStatus.Invalid,
                LoadItemStatus.Waiting,
                LoadItemStatus.Pending,
                LoadItemStatus.Pickable,
                LoadItemStatus.Picking,
                LoadItemStatus.Picked,
                LoadItemStatus.Presequenced,
                LoadItemStatus.Sequenced,
                LoadItemStatus.Sequenced,   // Transferring
                LoadItemStatus.Done,
                LoadItemStatus.Loadable
            };
            for (int index = 0; index < statuses.Length; index++)
            {
                bool transferring = index == 8;
                (_, Color back) = LoadItem.GetLoadStatusColors(statuses[index], transferring, false);
                string text = transferring ? "Transferring" : statuses[index].ToText();
                _PaintLegendItem(graphics, x, y, width, back, false, text);
                y += LegendRowHeight;
            }

            if (_parameters != null && _parameters.ShowShortages)
            {
                y += 8;
                (_, Color shortageBack) = LoadItem.GetLoadStatusColors(LoadItemStatus.Pickable, false, false);
                _PaintLegendItem(graphics, x, y, width, shortageBack, true, "Shortage");
            }
        }

        private void _PaintLegendItem(Graphics graphics, int x, int y, int width, Color back, bool shortage, string text)
        {
            RectangleF swatch = new RectangleF(x, y + 2, 34, LegendRowHeight - 4);
            using (GraphicsPath path = BinTilePainter.CreateRoundedRectangle(swatch, 4f))
            using (SolidBrush brush = new SolidBrush(back))
            {
                graphics.FillPath(brush, path);
            }
            if (shortage)
            {
                using (GraphicsPath ring = BinTilePainter.CreateRoundedRectangle(RectangleF.Inflate(swatch, -1.5f, -1.5f), 3f))
                using (Pen pen = new Pen(Color.Red, 3f))
                {
                    graphics.DrawPath(pen, ring);
                }
            }
            TextRenderer.DrawText(
                graphics,
                text,
                _legendFont,
                new Rectangle(x + 44, y, width - 44, LegendRowHeight),
                StorageRackPalette.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private static void _PaintCard(Graphics graphics, Rectangle card)
        {
            using (GraphicsPath path = BinTilePainter.CreateRoundedRectangle(card, 8))
            using (SolidBrush brush = new SolidBrush(StorageRackPalette.Card))
            using (Pen pen = new Pen(StorageRackPalette.CardBorder))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }
        }

        private void _DisposeFonts()
        {
            _titleFont.Dispose();
            _valueFont.Dispose();
            _labelFont.Dispose();
            _legendTitleFont.Dispose();
            _legendFont.Dispose();
            _buttonFont.Dispose();
        }

        #endregion
    }
}
