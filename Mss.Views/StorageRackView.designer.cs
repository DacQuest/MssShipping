namespace Mss.Views
{
    partial class StorageRackView
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                _sectionFont.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(StorageRackView));
            this._binMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this._mnuPickOnly = new System.Windows.Forms.ToolStripMenuItem();
            this._mnuAudit = new System.Windows.Forms.ToolStripMenuItem();
            this._mnuDisabled = new System.Windows.Forms.ToolStripMenuItem();
            this.navigator = new System.Windows.Forms.ToolStrip();
            this._cmbCrane = new System.Windows.Forms.ToolStripComboBox();
            this._btnPreviousCrane = new System.Windows.Forms.ToolStripButton();
            this._btnNextCrane = new System.Windows.Forms.ToolStripButton();
            this._separator1 = new System.Windows.Forms.ToolStripSeparator();
            this._navigatorBtnRefreshItem = new System.Windows.Forms.ToolStripButton();
            this._separator2 = new System.Windows.Forms.ToolStripSeparator();
            this._ddReports = new System.Windows.Forms.ToolStripDropDownButton();
            this._mnuInventorySummary = new System.Windows.Forms.ToolStripMenuItem();
            this._mnuFullInventory = new System.Windows.Forms.ToolStripMenuItem();
            this._separator3 = new System.Windows.Forms.ToolStripSeparator();
            this._btnShowPalletIDs = new System.Windows.Forms.ToolStripButton();
            this._body = new System.Windows.Forms.Panel();
            this._totalsPanel = new System.Windows.Forms.Panel();
            this._lblTotalsTitle = new System.Windows.Forms.Label();
            this._lblCraneTotals = new System.Windows.Forms.Label();
            this._topGroup = new System.Windows.Forms.GroupBox();
            this._lblTopSummary = new System.Windows.Forms.Label();
            this._topGrid = new Mss.Views.RackSideGrid();
            this._lblAisle = new System.Windows.Forms.Label();
            this._bottomGroup = new System.Windows.Forms.GroupBox();
            this._lblBottomSummary = new System.Windows.Forms.Label();
            this._bottomGrid = new Mss.Views.RackSideGrid();
            this._detailsGroup = new System.Windows.Forms.GroupBox();
            this._lblLocation = new System.Windows.Forms.Label();
            this._lblLocationDetail = new System.Windows.Forms.Label();
            this._lblNoSelection = new System.Windows.Forms.Label();
            this._btnOpenInStorageView = new System.Windows.Forms.Button();
            this._legendGroup = new System.Windows.Forms.GroupBox();
            this._legendPanel = new Mss.Views.StorageRackCanvas();
            this._binMenu.SuspendLayout();
            this.navigator.SuspendLayout();
            this._body.SuspendLayout();
            this._totalsPanel.SuspendLayout();
            this._topGroup.SuspendLayout();
            this._bottomGroup.SuspendLayout();
            this._detailsGroup.SuspendLayout();
            this._legendGroup.SuspendLayout();
            this.SuspendLayout();
            // 
            // _binMenu
            // 
            this._binMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this._mnuAudit,
            this._mnuPickOnly,
            this._mnuDisabled});
            this._binMenu.Font = new System.Drawing.Font("Segoe UI", 9F);
            this._binMenu.Name = "_binMenu";
            this._binMenu.Size = new System.Drawing.Size(130, 70);
            // 
            // _mnuPickOnly
            // 
            this._mnuPickOnly.Name = "_mnuPickOnly";
            this._mnuPickOnly.Size = new System.Drawing.Size(129, 22);
            this._mnuPickOnly.Text = "Pick Only";
            this._mnuPickOnly.Click += new System.EventHandler(this._MnuPickOnly_Click);
            // 
            // _mnuAudit
            // 
            this._mnuAudit.Name = "_mnuAudit";
            this._mnuAudit.Size = new System.Drawing.Size(129, 22);
            this._mnuAudit.Text = "Audit";
            this._mnuAudit.Click += new System.EventHandler(this._MnuAudit_Click);
            // 
            // _mnuDisabled
            // 
            this._mnuDisabled.Name = "_mnuDisabled";
            this._mnuDisabled.Size = new System.Drawing.Size(129, 22);
            this._mnuDisabled.Text = "Disabled";
            this._mnuDisabled.Click += new System.EventHandler(this._MnuDisabled_Click);
            //
            // navigator
            //
            this.navigator.BackColor = System.Drawing.SystemColors.Control;
            this.navigator.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.navigator.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.navigator.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.navigator.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this._cmbCrane,
            this._btnPreviousCrane,
            this._btnNextCrane,
            this._separator1,
            this._navigatorBtnRefreshItem,
            this._separator2,
            this._ddReports,
            this._separator3,
            this._btnShowPalletIDs});
            this.navigator.Location = new System.Drawing.Point(0, 0);
            this.navigator.Name = "navigator";
            this.navigator.Padding = new System.Windows.Forms.Padding(5, 2, 5, 2);
            this.navigator.Size = new System.Drawing.Size(1280, 35);
            this.navigator.TabIndex = 0;
            //
            // _cmbCrane
            //
            this._cmbCrane.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._cmbCrane.Font = new System.Drawing.Font("Segoe UI", 9F);
            this._cmbCrane.Name = "_cmbCrane";
            this._cmbCrane.Size = new System.Drawing.Size(90, 31);
            this._cmbCrane.SelectedIndexChanged += new System.EventHandler(this._CmbCrane_SelectedIndexChanged);
            //
            // _btnPreviousCrane
            //
            this._btnPreviousCrane.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this._btnPreviousCrane.Name = "_btnPreviousCrane";
            this._btnPreviousCrane.Text = "◀";
            this._btnPreviousCrane.ToolTipText = "Previous Crane";
            this._btnPreviousCrane.Click += new System.EventHandler(this._BtnPreviousCrane_Click);
            //
            // _btnNextCrane
            //
            this._btnNextCrane.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this._btnNextCrane.Name = "_btnNextCrane";
            this._btnNextCrane.Text = "▶";
            this._btnNextCrane.ToolTipText = "Next Crane";
            this._btnNextCrane.Click += new System.EventHandler(this._BtnNextCrane_Click);
            //
            // _separator1
            //
            this._separator1.Name = "_separator1";
            //
            // _navigatorBtnRefreshItem
            //
            this._navigatorBtnRefreshItem.Image = ((System.Drawing.Image)(resources.GetObject("_navigatorBtnRefreshItem.Image")));
            this._navigatorBtnRefreshItem.Name = "_navigatorBtnRefreshItem";
            this._navigatorBtnRefreshItem.Text = "Refresh";
            this._navigatorBtnRefreshItem.ToolTipText = "Refresh Now";
            this._navigatorBtnRefreshItem.Click += new System.EventHandler(this._NavigatorBtnRefreshItem_Click);
            //
            // _separator2
            //
            this._separator2.Name = "_separator2";
            //
            // _ddReports
            // 
            this._ddReports.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this._ddReports.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this._mnuInventorySummary,
            this._mnuFullInventory});
            this._ddReports.Name = "_ddReports";
            this._ddReports.Text = "Reports";
            // 
            // _mnuInventorySummary
            // 
            this._mnuInventorySummary.Name = "_mnuInventorySummary";
            this._mnuInventorySummary.Text = "Inventory Summary";
            this._mnuInventorySummary.Click += new System.EventHandler(this._MnuInventorySummary_Click);
            // 
            // _mnuFullInventory
            // 
            this._mnuFullInventory.Name = "_mnuFullInventory";
            this._mnuFullInventory.Text = "Full Inventory";
            this._mnuFullInventory.Click += new System.EventHandler(this._MnuFullInventory_Click);
            // 
            // _separator3
            // 
            this._separator3.Name = "_separator3";
            // 
            // _btnShowPalletIDs
            // 
            this._btnShowPalletIDs.CheckOnClick = true;
            this._btnShowPalletIDs.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this._btnShowPalletIDs.Name = "_btnShowPalletIDs";
            this._btnShowPalletIDs.Text = "Pallet IDs";
            this._btnShowPalletIDs.ToolTipText = "Show the Pallet ID in each bin";
            this._btnShowPalletIDs.CheckedChanged += new System.EventHandler(this._BtnShowPalletIDs_CheckedChanged);
            //
            // _body
            //
            this._body.AutoScroll = true;
            this._body.Controls.Add(this._totalsPanel);
            this._body.Controls.Add(this._topGroup);
            this._body.Controls.Add(this._lblAisle);
            this._body.Controls.Add(this._bottomGroup);
            this._body.Controls.Add(this._detailsGroup);
            this._body.Controls.Add(this._legendGroup);
            this._body.Dock = System.Windows.Forms.DockStyle.Fill;
            this._body.Location = new System.Drawing.Point(0, 35);
            this._body.Name = "_body";
            this._body.Size = new System.Drawing.Size(1280, 765);
            this._body.TabIndex = 1;
            this._body.Resize += new System.EventHandler(this._Body_Resize);
            //
            // _totalsPanel
            //
            this._totalsPanel.BackColor = System.Drawing.SystemColors.Window;
            this._totalsPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._totalsPanel.Controls.Add(this._lblTotalsTitle);
            this._totalsPanel.Controls.Add(this._lblCraneTotals);
            this._totalsPanel.Location = new System.Drawing.Point(8, 8);
            this._totalsPanel.Name = "_totalsPanel";
            this._totalsPanel.Size = new System.Drawing.Size(1264, 28);
            this._totalsPanel.TabIndex = 5;
            // 
            // _lblTotalsTitle
            // 
            this._lblTotalsTitle.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this._lblTotalsTitle.Location = new System.Drawing.Point(8, 0);
            this._lblTotalsTitle.Name = "_lblTotalsTitle";
            this._lblTotalsTitle.Size = new System.Drawing.Size(120, 26);
            this._lblTotalsTitle.TabIndex = 0;
            this._lblTotalsTitle.Text = "Crane 1 Totals";
            this._lblTotalsTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _lblCraneTotals
            // 
            this._lblCraneTotals.Location = new System.Drawing.Point(128, 0);
            this._lblCraneTotals.Name = "_lblCraneTotals";
            this._lblCraneTotals.Size = new System.Drawing.Size(1128, 26);
            this._lblCraneTotals.TabIndex = 1;
            this._lblCraneTotals.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _topGroup
            // 
            this._topGroup.Controls.Add(this._lblTopSummary);
            this._topGroup.Controls.Add(this._topGrid);
            this._topGroup.Location = new System.Drawing.Point(8, 8);
            this._topGroup.Name = "_topGroup";
            this._topGroup.Size = new System.Drawing.Size(900, 340);
            this._topGroup.TabIndex = 0;
            this._topGroup.TabStop = false;
            this._topGroup.Text = "Crane 1 - Side 1";
            //
            // _lblTopSummary
            //
            this._lblTopSummary.Location = new System.Drawing.Point(8, 20);
            this._lblTopSummary.Name = "_lblTopSummary";
            this._lblTopSummary.Size = new System.Drawing.Size(880, 18);
            this._lblTopSummary.TabIndex = 0;
            this._lblTopSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // _topGrid
            //
            this._topGrid.EnableSort = false;
            this._topGrid.Location = new System.Drawing.Point(8, 42);
            this._topGrid.Name = "_topGrid";
            this._topGrid.Size = new System.Drawing.Size(880, 290);
            this._topGrid.TabIndex = 1;
            this._topGrid.TabStop = true;
            //
            // _lblAisle
            //
            this._lblAisle.BackColor = System.Drawing.Color.DimGray;
            this._lblAisle.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._lblAisle.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this._lblAisle.ForeColor = System.Drawing.Color.White;
            this._lblAisle.Location = new System.Drawing.Point(8, 356);
            this._lblAisle.Name = "_lblAisle";
            this._lblAisle.Size = new System.Drawing.Size(900, 26);
            this._lblAisle.TabIndex = 1;
            this._lblAisle.Text = "CRANE 1 AISLE";
            this._lblAisle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // _bottomGroup
            //
            this._bottomGroup.Controls.Add(this._lblBottomSummary);
            this._bottomGroup.Controls.Add(this._bottomGrid);
            this._bottomGroup.Location = new System.Drawing.Point(8, 390);
            this._bottomGroup.Name = "_bottomGroup";
            this._bottomGroup.Size = new System.Drawing.Size(900, 340);
            this._bottomGroup.TabIndex = 2;
            this._bottomGroup.TabStop = false;
            this._bottomGroup.Text = "Crane 1 - Side 2";
            //
            // _lblBottomSummary
            //
            this._lblBottomSummary.Location = new System.Drawing.Point(8, 20);
            this._lblBottomSummary.Name = "_lblBottomSummary";
            this._lblBottomSummary.Size = new System.Drawing.Size(880, 18);
            this._lblBottomSummary.TabIndex = 0;
            this._lblBottomSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // _bottomGrid
            //
            this._bottomGrid.EnableSort = false;
            this._bottomGrid.Location = new System.Drawing.Point(8, 42);
            this._bottomGrid.Name = "_bottomGrid";
            this._bottomGrid.Size = new System.Drawing.Size(880, 290);
            this._bottomGrid.TabIndex = 1;
            this._bottomGrid.TabStop = true;
            //
            // _detailsGroup
            //
            this._detailsGroup.Controls.Add(this._lblLocation);
            this._detailsGroup.Controls.Add(this._lblLocationDetail);
            this._detailsGroup.Controls.Add(this._lblNoSelection);
            this._detailsGroup.Controls.Add(this._btnOpenInStorageView);
            this._detailsGroup.Location = new System.Drawing.Point(972, 8);
            this._detailsGroup.Name = "_detailsGroup";
            this._detailsGroup.Size = new System.Drawing.Size(300, 480);
            this._detailsGroup.TabIndex = 3;
            this._detailsGroup.TabStop = false;
            this._detailsGroup.Text = "Bin Details";
            //
            // _lblLocation
            //
            this._lblLocation.Font = new System.Drawing.Font("Segoe UI", 14.25F, System.Drawing.FontStyle.Bold);
            this._lblLocation.Location = new System.Drawing.Point(10, 22);
            this._lblLocation.Name = "_lblLocation";
            this._lblLocation.Size = new System.Drawing.Size(280, 30);
            this._lblLocation.TabIndex = 0;
            this._lblLocation.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // _lblLocationDetail
            //
            this._lblLocationDetail.Location = new System.Drawing.Point(10, 52);
            this._lblLocationDetail.Name = "_lblLocationDetail";
            this._lblLocationDetail.Size = new System.Drawing.Size(280, 18);
            this._lblLocationDetail.TabIndex = 1;
            this._lblLocationDetail.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // _lblNoSelection
            //
            this._lblNoSelection.Location = new System.Drawing.Point(10, 22);
            this._lblNoSelection.Name = "_lblNoSelection";
            this._lblNoSelection.Size = new System.Drawing.Size(280, 40);
            this._lblNoSelection.TabIndex = 2;
            //
            // _btnOpenInStorageView
            //
            this._btnOpenInStorageView.Location = new System.Drawing.Point(10, 444);
            this._btnOpenInStorageView.Name = "_btnOpenInStorageView";
            this._btnOpenInStorageView.Size = new System.Drawing.Size(280, 28);
            this._btnOpenInStorageView.TabIndex = 3;
            this._btnOpenInStorageView.Text = "Open in Storage View";
            this._btnOpenInStorageView.UseVisualStyleBackColor = true;
            this._btnOpenInStorageView.Click += new System.EventHandler(this._BtnOpenInStorageView_Click);
            //
            // _legendGroup
            //
            this._legendGroup.Controls.Add(this._legendPanel);
            this._legendGroup.Location = new System.Drawing.Point(972, 496);
            this._legendGroup.Name = "_legendGroup";
            this._legendGroup.Size = new System.Drawing.Size(300, 260);
            this._legendGroup.TabIndex = 4;
            this._legendGroup.TabStop = false;
            this._legendGroup.Text = "Legend";
            //
            // _legendPanel
            //
            this._legendPanel.BackColor = System.Drawing.SystemColors.Control;
            this._legendPanel.Location = new System.Drawing.Point(8, 20);
            this._legendPanel.Name = "_legendPanel";
            this._legendPanel.Size = new System.Drawing.Size(284, 232);
            this._legendPanel.TabIndex = 0;
            this._legendPanel.Paint += new System.Windows.Forms.PaintEventHandler(this._LegendPanel_Paint);
            //
            // StorageRackView
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this._body);
            this.Controls.Add(this.navigator);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "StorageRackView";
            this.Size = new System.Drawing.Size(1280, 800);
            this._binMenu.ResumeLayout(false);
            this.navigator.ResumeLayout(false);
            this.navigator.PerformLayout();
            this._body.ResumeLayout(false);
            this._totalsPanel.ResumeLayout(false);
            this._topGroup.ResumeLayout(false);
            this._bottomGroup.ResumeLayout(false);
            this._detailsGroup.ResumeLayout(false);
            this._legendGroup.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ContextMenuStrip _binMenu;
        private System.Windows.Forms.ToolStripMenuItem _mnuPickOnly;
        private System.Windows.Forms.ToolStripMenuItem _mnuAudit;
        private System.Windows.Forms.ToolStripMenuItem _mnuDisabled;
        protected System.Windows.Forms.ToolStrip navigator;
        private System.Windows.Forms.ToolStripComboBox _cmbCrane;
        private System.Windows.Forms.ToolStripButton _btnPreviousCrane;
        private System.Windows.Forms.ToolStripButton _btnNextCrane;
        private System.Windows.Forms.ToolStripSeparator _separator1;
        protected System.Windows.Forms.ToolStripButton _navigatorBtnRefreshItem;
        private System.Windows.Forms.ToolStripSeparator _separator2;
        private System.Windows.Forms.ToolStripDropDownButton _ddReports;
        private System.Windows.Forms.ToolStripMenuItem _mnuInventorySummary;
        private System.Windows.Forms.ToolStripMenuItem _mnuFullInventory;
        private System.Windows.Forms.ToolStripSeparator _separator3;
        private System.Windows.Forms.ToolStripButton _btnShowPalletIDs;
        private System.Windows.Forms.Panel _body;
        private System.Windows.Forms.Panel _totalsPanel;
        private System.Windows.Forms.Label _lblTotalsTitle;
        private System.Windows.Forms.Label _lblCraneTotals;
        private System.Windows.Forms.GroupBox _topGroup;
        private System.Windows.Forms.Label _lblTopSummary;
        private RackSideGrid _topGrid;
        private System.Windows.Forms.Label _lblAisle;
        private System.Windows.Forms.GroupBox _bottomGroup;
        private System.Windows.Forms.Label _lblBottomSummary;
        private RackSideGrid _bottomGrid;
        private System.Windows.Forms.GroupBox _detailsGroup;
        private System.Windows.Forms.Label _lblLocation;
        private System.Windows.Forms.Label _lblLocationDetail;
        private System.Windows.Forms.Label _lblNoSelection;
        private System.Windows.Forms.Button _btnOpenInStorageView;
        private System.Windows.Forms.GroupBox _legendGroup;
        private StorageRackCanvas _legendPanel;
    }
}
