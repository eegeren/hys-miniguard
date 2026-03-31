#nullable enable

namespace MiniGuard;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;
    private TextBox txtFolderPath = null!;
    private Button btnBrowse = null!;
    private Button btnScan = null!;
    private Button btnQuarantine = null!;
    private Button btnStartAgent = null!;
    private Button btnStopAgent = null!;
    private CheckBox chkRecursive = null!;
    private CheckBox chkAutoQuarantine = null!;
    private CheckBox chkStartWithWindows = null!;
    private CheckBox chkStartAgentOnLaunch = null!;
    private ListView lvResults = null!;
    private ColumnHeader colFileName = null!;
    private ColumnHeader colExtension = null!;
    private ColumnHeader colStatus = null!;
    private ColumnHeader colSize = null!;
    private ColumnHeader colHash = null!;
    private ColumnHeader colFullPath = null!;
    private Label lblStatus = null!;
    private Label lblAgentStatus = null!;
    private Label lblWatchedFolders = null!;
    private ListBox lstWatchedFolders = null!;
    private FolderBrowserDialog folderBrowserDialog = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        txtFolderPath = new TextBox();
        btnBrowse = new Button();
        btnScan = new Button();
        btnQuarantine = new Button();
        btnStartAgent = new Button();
        btnStopAgent = new Button();
        chkRecursive = new CheckBox();
        chkAutoQuarantine = new CheckBox();
        chkStartWithWindows = new CheckBox();
        chkStartAgentOnLaunch = new CheckBox();
        lvResults = new ListView();
        colFileName = new ColumnHeader();
        colExtension = new ColumnHeader();
        colStatus = new ColumnHeader();
        colSize = new ColumnHeader();
        colHash = new ColumnHeader();
        colFullPath = new ColumnHeader();
        lblStatus = new Label();
        lblAgentStatus = new Label();
        lblWatchedFolders = new Label();
        lstWatchedFolders = new ListBox();
        folderBrowserDialog = new FolderBrowserDialog();
        SuspendLayout();
        // 
        // txtFolderPath
        // 
        txtFolderPath.Location = new Point(12, 12);
        txtFolderPath.Name = "txtFolderPath";
        txtFolderPath.Size = new Size(540, 23);
        txtFolderPath.TabIndex = 0;
        // 
        // btnBrowse
        // 
        btnBrowse.Location = new Point(558, 11);
        btnBrowse.Name = "btnBrowse";
        btnBrowse.Size = new Size(90, 25);
        btnBrowse.TabIndex = 1;
        btnBrowse.Text = "Browse";
        btnBrowse.UseVisualStyleBackColor = true;
        btnBrowse.Click += btnBrowse_Click;
        // 
        // btnScan
        // 
        btnScan.Location = new Point(654, 11);
        btnScan.Name = "btnScan";
        btnScan.Size = new Size(90, 25);
        btnScan.TabIndex = 2;
        btnScan.Text = "Scan";
        btnScan.UseVisualStyleBackColor = true;
        btnScan.Click += btnScan_Click;
        // 
        // btnQuarantine
        // 
        btnQuarantine.Location = new Point(750, 11);
        btnQuarantine.Name = "btnQuarantine";
        btnQuarantine.Size = new Size(140, 25);
        btnQuarantine.TabIndex = 3;
        btnQuarantine.Text = "Quarantine Selected";
        btnQuarantine.UseVisualStyleBackColor = true;
        btnQuarantine.Click += btnQuarantine_Click;
        // 
        // btnStartAgent
        // 
        btnStartAgent.Location = new Point(896, 11);
        btnStartAgent.Name = "btnStartAgent";
        btnStartAgent.Size = new Size(95, 25);
        btnStartAgent.TabIndex = 4;
        btnStartAgent.Text = "Start Agent";
        btnStartAgent.UseVisualStyleBackColor = true;
        btnStartAgent.Click += btnStartAgent_Click;
        // 
        // btnStopAgent
        // 
        btnStopAgent.Location = new Point(997, 11);
        btnStopAgent.Name = "btnStopAgent";
        btnStopAgent.Size = new Size(95, 25);
        btnStopAgent.TabIndex = 5;
        btnStopAgent.Text = "Stop Agent";
        btnStopAgent.UseVisualStyleBackColor = true;
        btnStopAgent.Click += btnStopAgent_Click;
        // 
        // chkRecursive
        // 
        chkRecursive.AutoSize = true;
        chkRecursive.Checked = true;
        chkRecursive.CheckState = CheckState.Checked;
        chkRecursive.Location = new Point(12, 45);
        chkRecursive.Name = "chkRecursive";
        chkRecursive.Size = new Size(126, 19);
        chkRecursive.TabIndex = 6;
        chkRecursive.Text = "Scan subfolders";
        chkRecursive.UseVisualStyleBackColor = true;
        // 
        // chkAutoQuarantine
        // 
        chkAutoQuarantine.AutoSize = true;
        chkAutoQuarantine.Location = new Point(154, 45);
        chkAutoQuarantine.Name = "chkAutoQuarantine";
        chkAutoQuarantine.Size = new Size(179, 19);
        chkAutoQuarantine.TabIndex = 7;
        chkAutoQuarantine.Text = "Auto quarantine malicious";
        chkAutoQuarantine.UseVisualStyleBackColor = true;
        chkAutoQuarantine.CheckedChanged += chkAutoQuarantine_CheckedChanged;
        // 
        // chkStartWithWindows
        // 
        chkStartWithWindows.AutoSize = true;
        chkStartWithWindows.Location = new Point(349, 45);
        chkStartWithWindows.Name = "chkStartWithWindows";
        chkStartWithWindows.Size = new Size(128, 19);
        chkStartWithWindows.TabIndex = 8;
        chkStartWithWindows.Text = "Start with Windows";
        chkStartWithWindows.UseVisualStyleBackColor = true;
        chkStartWithWindows.CheckedChanged += chkStartWithWindows_CheckedChanged;
        // 
        // chkStartAgentOnLaunch
        // 
        chkStartAgentOnLaunch.AutoSize = true;
        chkStartAgentOnLaunch.Location = new Point(493, 45);
        chkStartAgentOnLaunch.Name = "chkStartAgentOnLaunch";
        chkStartAgentOnLaunch.Size = new Size(147, 19);
        chkStartAgentOnLaunch.TabIndex = 9;
        chkStartAgentOnLaunch.Text = "Start agent on launch";
        chkStartAgentOnLaunch.UseVisualStyleBackColor = true;
        chkStartAgentOnLaunch.CheckedChanged += chkStartAgentOnLaunch_CheckedChanged;
        // 
        // lblAgentStatus
        // 
        lblAgentStatus.AutoSize = true;
        lblAgentStatus.Location = new Point(660, 46);
        lblAgentStatus.Name = "lblAgentStatus";
        lblAgentStatus.Size = new Size(90, 15);
        lblAgentStatus.TabIndex = 10;
        lblAgentStatus.Text = "Agent: Stopped";
        // 
        // lblWatchedFolders
        // 
        lblWatchedFolders.AutoSize = true;
        lblWatchedFolders.Location = new Point(930, 46);
        lblWatchedFolders.Name = "lblWatchedFolders";
        lblWatchedFolders.Size = new Size(92, 15);
        lblWatchedFolders.TabIndex = 11;
        lblWatchedFolders.Text = "Watched Folders";
        // 
        // lstWatchedFolders
        // 
        lstWatchedFolders.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
        lstWatchedFolders.FormattingEnabled = true;
        lstWatchedFolders.HorizontalScrollbar = true;
        lstWatchedFolders.ItemHeight = 15;
        lstWatchedFolders.Location = new Point(930, 74);
        lstWatchedFolders.Name = "lstWatchedFolders";
        lstWatchedFolders.Size = new Size(182, 409);
        lstWatchedFolders.TabIndex = 12;
        // 
        // lvResults
        // 
        lvResults.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lvResults.Columns.AddRange(new ColumnHeader[] { colFileName, colExtension, colStatus, colSize, colHash, colFullPath });
        lvResults.FullRowSelect = true;
        lvResults.GridLines = true;
        lvResults.Location = new Point(12, 74);
        lvResults.MultiSelect = true;
        lvResults.Name = "lvResults";
        lvResults.Size = new Size(900, 409);
        lvResults.TabIndex = 13;
        lvResults.UseCompatibleStateImageBehavior = false;
        lvResults.View = View.Details;
        // 
        // colFileName
        // 
        colFileName.Text = "FileName";
        colFileName.Width = 150;
        // 
        // colExtension
        // 
        colExtension.Text = "Extension";
        colExtension.Width = 80;
        // 
        // colStatus
        // 
        colStatus.Text = "Status";
        colStatus.Width = 150;
        // 
        // colSize
        // 
        colSize.Text = "Size";
        colSize.Width = 90;
        // 
        // colHash
        // 
        colHash.Text = "Hash";
        colHash.Width = 220;
        // 
        // colFullPath
        // 
        colFullPath.Text = "FullPath";
        colFullPath.Width = 600;
        // 
        // lblStatus
        // 
        lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblStatus.BorderStyle = BorderStyle.Fixed3D;
        lblStatus.Location = new Point(12, 497);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(1100, 23);
        lblStatus.TabIndex = 14;
        lblStatus.Text = "Ready";
        lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1124, 529);
        Controls.Add(lblStatus);
        Controls.Add(lvResults);
        Controls.Add(lstWatchedFolders);
        Controls.Add(lblWatchedFolders);
        Controls.Add(lblAgentStatus);
        Controls.Add(chkStartAgentOnLaunch);
        Controls.Add(chkStartWithWindows);
        Controls.Add(chkAutoQuarantine);
        Controls.Add(chkRecursive);
        Controls.Add(btnStopAgent);
        Controls.Add(btnStartAgent);
        Controls.Add(btnQuarantine);
        Controls.Add(btnScan);
        Controls.Add(btnBrowse);
        Controls.Add(txtFolderPath);
        MinimumSize = new Size(1140, 568);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "MiniGuard";
        ResumeLayout(false);
        PerformLayout();
    }
}
