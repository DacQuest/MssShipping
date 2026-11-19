namespace Mss.Views
{
    partial class SlugsView2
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
                _DisposeFonts();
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SlugsView2));
            this.navigator = new System.Windows.Forms.ToolStrip();
            this._navigatorBtnRefreshItem = new System.Windows.Forms.ToolStripButton();
            this._navigatorSepReleaseNewLoad = new System.Windows.Forms.ToolStripSeparator();
            this._navigatorBtnReleaseBroadcast = new System.Windows.Forms.ToolStripButton();
            this._scrollHost = new System.Windows.Forms.Panel();
            this._canvas = new Mss.Views.StorageRackCanvas();
            this._slugAGridUpper = new Mss.Views.SlugGrid2();
            this._slugAGridLower = new Mss.Views.SlugGrid2();
            this._slugBGridUpper = new Mss.Views.SlugGrid2();
            this._slugBGridLower = new Mss.Views.SlugGrid2();
            this._btnAbortLoadA = new Mss.Views.CardButton();
            this._btnCloseReopenLoadA = new Mss.Views.CardButton();
            this._btnAcceptLoadA = new Mss.Views.CardButton();
            this._btnAbortLoadB = new Mss.Views.CardButton();
            this._btnCloseReopenLoadB = new Mss.Views.CardButton();
            this._btnAcceptLoadB = new Mss.Views.CardButton();
            this.navigator.SuspendLayout();
            this._scrollHost.SuspendLayout();
            this._canvas.SuspendLayout();
            this.SuspendLayout();
            //
            // navigator
            //
            this.navigator.BackColor = System.Drawing.Color.White;
            this.navigator.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.navigator.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.navigator.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.navigator.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this._navigatorBtnRefreshItem,
            this._navigatorSepReleaseNewLoad,
            this._navigatorBtnReleaseBroadcast});
            this.navigator.Location = new System.Drawing.Point(0, 0);
            this.navigator.Name = "navigator";
            this.navigator.Padding = new System.Windows.Forms.Padding(10, 4, 10, 4);
            this.navigator.RenderMode = System.Windows.Forms.ToolStripRenderMode.System;
            this.navigator.Size = new System.Drawing.Size(1651, 37);
            this.navigator.TabIndex = 0;
            //
            // _navigatorBtnRefreshItem
            //
            this._navigatorBtnRefreshItem.Image = ((System.Drawing.Image)(resources.GetObject("_navigatorBtnRefreshItem.Image")));
            this._navigatorBtnRefreshItem.Name = "_navigatorBtnRefreshItem";
            this._navigatorBtnRefreshItem.Text = "Refresh";
            this._navigatorBtnRefreshItem.ToolTipText = "Refresh";
            this._navigatorBtnRefreshItem.Click += new System.EventHandler(this._NavigatorBtnRefreshItem_Click);
            //
            // _navigatorSepReleaseNewLoad
            //
            this._navigatorSepReleaseNewLoad.Name = "_navigatorSepReleaseNewLoad";
            this._navigatorSepReleaseNewLoad.Visible = false;
            //
            // _navigatorBtnReleaseBroadcast
            //
            this._navigatorBtnReleaseBroadcast.Enabled = false;
            this._navigatorBtnReleaseBroadcast.Image = global::Mss.Views.Properties.Resources.PurpleRelease24;
            this._navigatorBtnReleaseBroadcast.ImageTransparentColor = System.Drawing.Color.Magenta;
            this._navigatorBtnReleaseBroadcast.Name = "_navigatorBtnReleaseBroadcast";
            this._navigatorBtnReleaseBroadcast.Text = "Release Broadcast";
            this._navigatorBtnReleaseBroadcast.Visible = false;
            this._navigatorBtnReleaseBroadcast.Click += new System.EventHandler(this._NavigatorBtnReleaseBroadcast_Click);
            //
            // _scrollHost
            //
            this._scrollHost.AutoScroll = true;
            this._scrollHost.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(244)))), ((int)(((byte)(248)))));
            this._scrollHost.Controls.Add(this._canvas);
            this._scrollHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this._scrollHost.Name = "_scrollHost";
            this._scrollHost.TabIndex = 1;
            this._scrollHost.Resize += new System.EventHandler(this._ScrollHost_Resize);
            //
            // _canvas
            //
            this._canvas.Controls.Add(this._slugAGridUpper);
            this._canvas.Controls.Add(this._slugAGridLower);
            this._canvas.Controls.Add(this._slugBGridUpper);
            this._canvas.Controls.Add(this._slugBGridLower);
            this._canvas.Controls.Add(this._btnAbortLoadA);
            this._canvas.Controls.Add(this._btnCloseReopenLoadA);
            this._canvas.Controls.Add(this._btnAcceptLoadA);
            this._canvas.Controls.Add(this._btnAbortLoadB);
            this._canvas.Controls.Add(this._btnCloseReopenLoadB);
            this._canvas.Controls.Add(this._btnAcceptLoadB);
            this._canvas.Location = new System.Drawing.Point(0, 0);
            this._canvas.Name = "_canvas";
            this._canvas.TabIndex = 0;
            this._canvas.Paint += new System.Windows.Forms.PaintEventHandler(this._Canvas_Paint);
            this._canvas.Resize += new System.EventHandler(this._Canvas_Resize);
            //
            // _slugAGridUpper
            //
            this._slugAGridUpper.EnableSort = false;
            this._slugAGridUpper.Name = "_slugAGridUpper";
            this._slugAGridUpper.OptimizeMode = SourceGrid.CellOptimizeMode.ForRows;
            this._slugAGridUpper.SelectionMode = SourceGrid.GridSelectionMode.Cell;
            this._slugAGridUpper.TabIndex = 6;
            this._slugAGridUpper.TabStop = true;
            this._slugAGridUpper.ToolTipText = "";
            //
            // _slugAGridLower
            //
            this._slugAGridLower.EnableSort = false;
            this._slugAGridLower.Name = "_slugAGridLower";
            this._slugAGridLower.OptimizeMode = SourceGrid.CellOptimizeMode.ForRows;
            this._slugAGridLower.SelectionMode = SourceGrid.GridSelectionMode.Cell;
            this._slugAGridLower.TabIndex = 7;
            this._slugAGridLower.TabStop = true;
            this._slugAGridLower.ToolTipText = "";
            //
            // _slugBGridUpper
            //
            this._slugBGridUpper.EnableSort = false;
            this._slugBGridUpper.Name = "_slugBGridUpper";
            this._slugBGridUpper.OptimizeMode = SourceGrid.CellOptimizeMode.ForRows;
            this._slugBGridUpper.SelectionMode = SourceGrid.GridSelectionMode.Cell;
            this._slugBGridUpper.TabIndex = 8;
            this._slugBGridUpper.TabStop = true;
            this._slugBGridUpper.ToolTipText = "";
            //
            // _slugBGridLower
            //
            this._slugBGridLower.EnableSort = false;
            this._slugBGridLower.Name = "_slugBGridLower";
            this._slugBGridLower.OptimizeMode = SourceGrid.CellOptimizeMode.ForRows;
            this._slugBGridLower.SelectionMode = SourceGrid.GridSelectionMode.Cell;
            this._slugBGridLower.TabIndex = 9;
            this._slugBGridLower.TabStop = true;
            this._slugBGridLower.ToolTipText = "";
            //
            // _btnAbortLoadA
            //
            this._btnAbortLoadA.Enabled = false;
            this._btnAbortLoadA.Image = global::Mss.Views.Properties.Resources.RedWhiteProhibited24;
            this._btnAbortLoadA.Name = "_btnAbortLoadA";
            this._btnAbortLoadA.TabIndex = 0;
            this._btnAbortLoadA.Text = "Abort Load A";
            this._btnAbortLoadA.Visible = false;
            this._btnAbortLoadA.Click += new System.EventHandler(this._BtnAbortLoadA_Click);
            //
            // _btnCloseReopenLoadA
            //
            this._btnCloseReopenLoadA.Enabled = false;
            this._btnCloseReopenLoadA.Image = global::Mss.Views.Properties.Resources.RedMinus24;
            this._btnCloseReopenLoadA.Name = "_btnCloseReopenLoadA";
            this._btnCloseReopenLoadA.TabIndex = 1;
            this._btnCloseReopenLoadA.Text = "Close Load A";
            this._btnCloseReopenLoadA.Visible = false;
            this._btnCloseReopenLoadA.Click += new System.EventHandler(this._BtnCloseReopenLoadA_Click);
            //
            // _btnAcceptLoadA
            //
            this._btnAcceptLoadA.Enabled = false;
            this._btnAcceptLoadA.Image = global::Mss.Views.Properties.Resources.GreenCheckFancy24;
            this._btnAcceptLoadA.Name = "_btnAcceptLoadA";
            this._btnAcceptLoadA.TabIndex = 2;
            this._btnAcceptLoadA.Text = "Accept Load A";
            this._btnAcceptLoadA.Visible = false;
            this._btnAcceptLoadA.Click += new System.EventHandler(this._BtnAcceptLoadA_Click);
            //
            // _btnAbortLoadB
            //
            this._btnAbortLoadB.Enabled = false;
            this._btnAbortLoadB.Image = global::Mss.Views.Properties.Resources.RedWhiteProhibited24;
            this._btnAbortLoadB.Name = "_btnAbortLoadB";
            this._btnAbortLoadB.TabIndex = 3;
            this._btnAbortLoadB.Text = "Abort Load B";
            this._btnAbortLoadB.Visible = false;
            this._btnAbortLoadB.Click += new System.EventHandler(this._BtnAbortLoadB_Click);
            //
            // _btnCloseReopenLoadB
            //
            this._btnCloseReopenLoadB.Enabled = false;
            this._btnCloseReopenLoadB.Image = global::Mss.Views.Properties.Resources.RedMinus24;
            this._btnCloseReopenLoadB.Name = "_btnCloseReopenLoadB";
            this._btnCloseReopenLoadB.TabIndex = 4;
            this._btnCloseReopenLoadB.Text = "Close Load B";
            this._btnCloseReopenLoadB.Visible = false;
            this._btnCloseReopenLoadB.Click += new System.EventHandler(this._BtnCloseReopenLoadB_Click);
            //
            // _btnAcceptLoadB
            //
            this._btnAcceptLoadB.Enabled = false;
            this._btnAcceptLoadB.Image = global::Mss.Views.Properties.Resources.GreenCheckFancy24;
            this._btnAcceptLoadB.Name = "_btnAcceptLoadB";
            this._btnAcceptLoadB.TabIndex = 5;
            this._btnAcceptLoadB.Text = "Accept Load B";
            this._btnAcceptLoadB.Visible = false;
            this._btnAcceptLoadB.Click += new System.EventHandler(this._BtnAcceptLoadB_Click);
            //
            // SlugsView2
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(244)))), ((int)(((byte)(248)))));
            this.Controls.Add(this._scrollHost);
            this.Controls.Add(this.navigator);
            this.Name = "SlugsView2";
            this.Size = new System.Drawing.Size(1651, 912);
            this.navigator.ResumeLayout(false);
            this.navigator.PerformLayout();
            this._canvas.ResumeLayout(false);
            this._scrollHost.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        protected System.Windows.Forms.ToolStrip navigator;
        protected System.Windows.Forms.ToolStripButton _navigatorBtnRefreshItem;
        private System.Windows.Forms.ToolStripSeparator _navigatorSepReleaseNewLoad;
        private System.Windows.Forms.ToolStripButton _navigatorBtnReleaseBroadcast;
        private System.Windows.Forms.Panel _scrollHost;
        private StorageRackCanvas _canvas;
        private SlugGrid2 _slugAGridUpper;
        private SlugGrid2 _slugAGridLower;
        private SlugGrid2 _slugBGridUpper;
        private SlugGrid2 _slugBGridLower;
        private Mss.Views.CardButton _btnAbortLoadA;
        private Mss.Views.CardButton _btnCloseReopenLoadA;
        private Mss.Views.CardButton _btnAcceptLoadA;
        private Mss.Views.CardButton _btnAbortLoadB;
        private Mss.Views.CardButton _btnCloseReopenLoadB;
        private Mss.Views.CardButton _btnAcceptLoadB;
    }
}
