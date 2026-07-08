using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;
using System.Text.Json;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace MultiDb
{
    public partial class Form1 : Form
    {
        // UI controls
        private TextBox txtQuery;
        private TextBox txtFile;
        private Button btnBrowse;
        private TextBox txtDbPattern;
        private Button btnExecute;
        private Button btnCancel;
        private CheckBox chkRollback;
        private ListBox lstLog;
        private TextBox txtHost;
        private TextBox txtPort;
        private TextBox txtUser;
        private TextBox txtPassword;
        private Button btnSaveConn;
        private Button btnTestConnection;
        private Button btnTogglePassword;
        private Label lblHost;
        private Label lblPort;
        private Label lblUser;
        private Label lblPassword;
        private Label lblDbPattern;
        private Label lblQuery;
        private DataGridView dgvLogs;
        private GroupBox grpLogs;
        private Button btnClearLogs;
        private Button btnExportLogs;
        private Button btnFilterLogs;
        private ProgressBar prgExecution;
        private Label lblProgress;
        private NumericUpDown numBatchSize;
        private Label lblBatchSize;
        private Label lblTotalAffected;
        private Label lblExecutionTime;
        private ToolTip toolTip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
        private ToolStripDropDownButton statusDatabaseCount;

        // New advanced UI controls
        private ComboBox cmbProfiles;
        private Button btnSaveProfile;
        private Button btnDeleteProfile;
        private ComboBox cmbQueryHistory;
        private Button btnLoadHistory;
        private TextBox txtLogSearch;
        private Panel pnlStatistics;
        private Label lblStatsSuccessCount;
        private Label lblStatsErrorCount;
        private Label lblStatsAvgDuration;
        private ContextMenuStrip contextMenuLogs;
        private Panel pnlConnectionCollapse;
        private Button btnCollapseConnection;
        private bool isConnectionCollapsed = false;

        // New UI controls for database preview
        private Button btnPreviewDatabases;
        private ListBox lstMatchingDatabases;
        private Label lblMatchingDatabases;

        // Connection settings
        private string host = "localhost";
        private string user = "postgres";
        private string password = "your_password";
        private int port = 5432;
        private const string ConnSettingsFile = "DbConnectionSettings.json";
        private const string ProfilesFile = "ConnectionProfiles.json";
        private const string QueryHistoryFile = "QueryHistory.json";
        private int totalRowsAffected;
        private bool isPasswordVisible = false;
        private CancellationTokenSource cancellationTokenSource;

        // Statistics
        private int successCount = 0;
        private int errorCount = 0;
        private List<TimeSpan> executionDurations = new List<TimeSpan>();
        private List<string> queryHistory = new List<string>();
        private Dictionary<string, ConnectionProfile> connectionProfiles = new Dictionary<string, ConnectionProfile>();

        public Form1()
        {
            InitializeComponent();
            InitializeCustomUI();
            LoadConnectionSettings();
            LoadProfiles();
            LoadQueryHistory();
        }

        private void InitializeCustomUI()
        {
            // Initialize ToolTip
            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 5000;
            toolTip.InitialDelay = 500;
            toolTip.ReshowDelay = 100;

            // Set form properties - START MAXIMIZED FOR FULL SCREEN
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "MultiDb Query Executor";
            this.Padding = new Padding(0);  // Remove form padding to maximize space
            this.AllowDrop = true;
            this.DragEnter += Form1_DragEnter;
            this.DragDrop += Form1_DragDrop;

            // Create main scrollable panel that will contain all content
            var mainPanel = new Panel
            {
                Location = new Point(0, 0),
                Width = this.ClientSize.Width,
                Height = this.ClientSize.Height - 22,  // Leave space for status strip
                AutoScroll = true,
                Dock = DockStyle.Fill,
                Padding = new Padding(15)
            };
            this.Controls.Add(mainPanel);

            // Improved layout constants
            const int labelWidth = 110;  // Increased to prevent truncation of longer labels
            const int controlWidth = 220;
            const int columnSpacing = 10;
            const int spacing = 12;
            const int groupPadding = 18;
            const int buttonHeight = 32;    
            int currentY = groupPadding;

            // Calculate groupbox width for 2 columns
            int col1X = groupPadding;
            int col2X = groupPadding + labelWidth + controlWidth + columnSpacing;
            int totalWidth = groupPadding + labelWidth + controlWidth + columnSpacing + labelWidth + controlWidth + groupPadding + 10;

            // Connection Info Group - Now with 2-column layout
            var grpConnection = new GroupBox
            {
                Text = "Connection Info",
                Location = new Point(groupPadding, currentY),
                Width = totalWidth,
                Height = 180,
                Padding = new Padding(groupPadding),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            // Collapse button
            btnCollapseConnection = new Button
            {
                Text = "▲",
                Location = new Point(grpConnection.Width - 38, 12),
                Width = 28,
                Height = 22,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9)
            };
            btnCollapseConnection.FlatAppearance.BorderSize = 0;
            btnCollapseConnection.Click += BtnCollapseConnection_Click;
            toolTip.SetToolTip(btnCollapseConnection, "Collapse/Expand section");
            grpConnection.Controls.Add(btnCollapseConnection);

            // Row 1: Profile (spans both columns)
            currentY = 32;
            var lblProfile = new Label
            {
                Text = "Profile:",
                Location = new Point(col1X, currentY),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpConnection.Controls.Add(lblProfile);

            int profileWidth = (controlWidth * 2) + columnSpacing + labelWidth - 130;
            cmbProfiles = new ComboBox
            {
                Location = new Point(col1X + labelWidth, currentY),
                Width = profileWidth,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Height = 26,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            cmbProfiles.SelectedIndexChanged += CmbProfiles_SelectedIndexChanged;
            toolTip.SetToolTip(cmbProfiles, "Select a saved connection profile");
            grpConnection.Controls.Add(cmbProfiles);
 
            btnSaveProfile = CreateIconButton("💾 Save", cmbProfiles.Right + 8, currentY - 2, 70, false);
            btnSaveProfile.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSaveProfile.Click += BtnSaveProfile_Click;
            toolTip.SetToolTip(btnSaveProfile, "Save current connection as profile");
            grpConnection.Controls.Add(btnSaveProfile);
 
            btnDeleteProfile = CreateIconButton("🗑 Del", btnSaveProfile.Right + 5, currentY - 2, 60, false);
            btnDeleteProfile.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnDeleteProfile.Click += BtnDeleteProfile_Click;
            toolTip.SetToolTip(btnDeleteProfile, "Delete selected profile");
            grpConnection.Controls.Add(btnDeleteProfile);

            currentY += 36;

            // Row 2: Column 1 - Host | Column 2 - Port
            lblHost = new Label
            {
                Text = "Host:",
                Location = new Point(col1X, currentY),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpConnection.Controls.Add(lblHost);

            txtHost = new TextBox
            {
                Location = new Point(col1X + labelWidth, currentY),
                Width = controlWidth,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle
            };
            toolTip.SetToolTip(txtHost, "Database server hostname or IP address (e.g., localhost, 192.168.1.100)");
            grpConnection.Controls.Add(txtHost);

            lblPort = new Label
            {
                Text = "Port:",
                Location = new Point(col2X, currentY),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            grpConnection.Controls.Add(lblPort);
 
            txtPort = new TextBox
            {
                Location = new Point(col2X + labelWidth, currentY),
                Width = controlWidth,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle,
                Text = "5432",
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            toolTip.SetToolTip(txtPort, "PostgreSQL port number (default: 5432)");
            grpConnection.Controls.Add(txtPort);

            currentY += 32;

            // Row 3: Column 1 - Username | Column 2 - Password
            lblUser = new Label
            {
                Text = "Username:",
                Location = new Point(col1X, currentY),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpConnection.Controls.Add(lblUser);

            txtUser = new TextBox
            {
                Location = new Point(col1X + labelWidth, currentY),
                Width = controlWidth,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle
            };
            toolTip.SetToolTip(txtUser, "Database username for authentication");
            grpConnection.Controls.Add(txtUser);

            lblPassword = new Label
            {
                Text = "Password:",
                Location = new Point(col2X, currentY),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            grpConnection.Controls.Add(lblPassword);
 
            txtPassword = new TextBox
            {
                Location = new Point(col2X + labelWidth, currentY),
                Width = controlWidth - 38,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            toolTip.SetToolTip(txtPassword, "Database password (will be saved locally)");
            grpConnection.Controls.Add(txtPassword);
 
            // Password toggle button
            btnTogglePassword = new Button
            {
                Text = "👁",
                Location = new Point(txtPassword.Right + 2, currentY - 5),
                Width = 36,
                Height = 35,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Emoji", 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                BackColor = Color.FromArgb(240, 240, 240),
                ForeColor = Color.Black
            };
            btnTogglePassword.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150);
            btnTogglePassword.FlatAppearance.BorderSize = 1;
            btnTogglePassword.Click += BtnTogglePassword_Click;
            toolTip.SetToolTip(btnTogglePassword, "Click to show/hide password");
            grpConnection.Controls.Add(btnTogglePassword);

            currentY += 38;

            // Row 4: Save and Test Connection buttons (centered)
            int buttonWidth = 150;
            int buttonsStartX = (grpConnection.Width - (buttonWidth * 2 + 12)) / 2;

            btnSaveConn = CreateStyledButton("&Save", buttonsStartX, currentY, buttonWidth, buttonHeight, false);
            btnSaveConn.Click += BtnSaveConn_Click;
            grpConnection.Controls.Add(btnSaveConn);

            btnTestConnection = CreateStyledButton("&Test Connection", btnSaveConn.Right + 12, currentY, buttonWidth, buttonHeight, false);
            btnTestConnection.Click += async (s, e) => await TestConnectionAsync();
            grpConnection.Controls.Add(btnTestConnection);

            mainPanel.Controls.Add(grpConnection);  // Add to mainPanel instead of this
            currentY = grpConnection.Bottom + spacing;

            // Query Execution Group
            // Reset label and control widths for Query section (single column layout)
            const int queryLabelWidth = 110;
            int queryControlWidth = totalWidth - (groupPadding * 2) - queryLabelWidth - 10;

            var grpQuery = new GroupBox
            {
                Text = "Query Execution",
                Location = new Point(groupPadding, currentY),
                Width = totalWidth,
                Height = 520,  // Increased from 450 to give more space
                Padding = new Padding(groupPadding),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            currentY = 32;

            // Query History
            var lblHistory = new Label
            {
                Text = "History:",
                Location = new Point(groupPadding, currentY),
                Width = queryLabelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpQuery.Controls.Add(lblHistory);

            cmbQueryHistory = new ComboBox
            {
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                Width = queryControlWidth - 102,
                Height = 26,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            toolTip.SetToolTip(cmbQueryHistory, "Select from recent queries");
            grpQuery.Controls.Add(cmbQueryHistory);

            btnLoadHistory = CreateStyledButton("📥 &Load", cmbQueryHistory.Right + 8, currentY - 2, 90, buttonHeight, false);
            btnLoadHistory.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnLoadHistory.Click += BtnLoadHistory_Click;
            toolTip.SetToolTip(btnLoadHistory, "Load selected query from history");
            grpQuery.Controls.Add(btnLoadHistory);

            currentY += 36;

            AddLabelAndTextBox(grpQuery, "DB Pattern: *", ref lblDbPattern, ref txtDbPattern, groupPadding, currentY, queryLabelWidth, queryControlWidth - 102);
            txtDbPattern.PlaceholderText = "Examples: .*  |  ^tenant_.*  |  ^prod_db_\\d+$  |  test.*";
            txtDbPattern.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            toolTip.SetToolTip(txtDbPattern, "Enter regex pattern to match databases\nExamples:\n  .*  (all databases)\n  ^tenant_.*  (starts with 'tenant_')\n  ^prod_db_\\d+$  (prod_db_1, prod_db_2, etc.)\n  test.*  (starts with 'test')");

            // Add preview databases button
            btnPreviewDatabases = CreateStyledButton("🔍 Preview", txtDbPattern.Right + 8, currentY, 90, buttonHeight, false);
            btnPreviewDatabases.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPreviewDatabases.Click += BtnPreviewDatabases_Click;
            toolTip.SetToolTip(btnPreviewDatabases, "Preview databases matching the pattern");
            grpQuery.Controls.Add(btnPreviewDatabases);

            currentY += 32;

            // Add batch size control
            lblBatchSize = new Label
            {
                Text = "Batch Size:",
                Location = new Point(groupPadding, currentY),
                Width = queryLabelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpQuery.Controls.Add(lblBatchSize);

            numBatchSize = new NumericUpDown
            {
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                Width = 100,
                Height = 24,
                Minimum = 1,
                Maximum = 10000,
                Value = 10,
                BorderStyle = BorderStyle.FixedSingle
            };
            toolTip.SetToolTip(numBatchSize, "Number of rows to process per batch operation");
            grpQuery.Controls.Add(numBatchSize);

            currentY += 32;

            // Add matching databases preview section
            lblMatchingDatabases = new Label
            {
                Text = "Matching Databases: (0)",
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                Visible = false
            };
            grpQuery.Controls.Add(lblMatchingDatabases);

            currentY += 24;

            lstMatchingDatabases = new ListBox
            {
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                Width = queryControlWidth,
                Height = 80,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Visible = false,
                SelectionMode = SelectionMode.One
            };
            lstMatchingDatabases.DoubleClick += (s, e) =>
            {
                if (lstMatchingDatabases.SelectedItem != null)
                {
                    txtDbPattern.Text = $"^{lstMatchingDatabases.SelectedItem}$";
                    MessageBox.Show($"Pattern updated to match exactly: {lstMatchingDatabases.SelectedItem}",
                        "Pattern Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            toolTip.SetToolTip(lstMatchingDatabases, "Double-click a database name to set pattern to match it exactly");
            grpQuery.Controls.Add(lstMatchingDatabases);

            currentY += lstMatchingDatabases.Height + spacing;

            // Query
            lblQuery = new Label
            {
                Text = "Query: *",
                Location = new Point(groupPadding, currentY),
                Width = queryLabelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            grpQuery.Controls.Add(lblQuery);

            txtQuery = new TextBox
            {
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                Width = queryControlWidth,
                Height = 90,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Consolas", 9),
                MaxLength = 0
            };
            toolTip.SetToolTip(txtQuery, "Enter SQL query to execute on matched databases. Use @batchSize parameter if needed. Drag & drop SQL files here!");
            txtQuery.AllowDrop = true;
            txtQuery.DragEnter += TxtQuery_DragEnter;
            txtQuery.DragDrop += TxtQuery_DragDrop;
            grpQuery.Controls.Add(txtQuery);
            currentY += txtQuery.Height + spacing;

            // File selection
            txtFile = new TextBox
            {
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                Width = queryControlWidth - 102,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            toolTip.SetToolTip(txtFile, "Path to SQL file to load (or drag & drop file anywhere)");
            grpQuery.Controls.Add(txtFile);

            btnBrowse = CreateStyledButton("&Browse...", txtFile.Right + 8, currentY, 90, buttonHeight, false);
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.Click += BtnBrowse_Click;
            grpQuery.Controls.Add(btnBrowse);
            currentY += 32;

            // Rollback checkbox
            chkRollback = new CheckBox
            {
                Text = "Rollback on error",
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                AutoSize = true
            };
            toolTip.SetToolTip(chkRollback, "Roll back transaction if any error occurs during execution");
            grpQuery.Controls.Add(chkRollback);

            // Execute and Cancel buttons
            int execButtonWidth = (queryControlWidth - 8) / 2;
            btnExecute = CreateStyledButton("▶ &Execute", queryLabelWidth + groupPadding, currentY + 38, execButtonWidth, buttonHeight, true);
            btnExecute.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnExecute.Click += BtnExecute_Click;
            grpQuery.Controls.Add(btnExecute);

            btnCancel = CreateStyledButton("⏹ &Cancel", btnExecute.Right + 8, currentY + 38, execButtonWidth, buttonHeight, false);
            btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCancel.Enabled = false;
            btnCancel.Click += BtnCancel_Click;
            btnCancel.BackColor = Color.FromArgb(240, 80, 80);
            btnCancel.ForeColor = Color.White;
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(200, 60, 60);
            toolTip.SetToolTip(btnCancel, "Cancel the current execution");
            grpQuery.Controls.Add(btnCancel);

            currentY += 38;

            // Add progress bar and label
            lblProgress = new Label
            {
                Text = "Progress:",
                Location = new Point(queryLabelWidth + groupPadding, currentY),
                AutoSize = true
            };
            grpQuery.Controls.Add(lblProgress);

            prgExecution = new ProgressBar
            {
                Location = new Point(queryLabelWidth + groupPadding + 72, currentY),
                Width = queryControlWidth - 72,
                Height = 22,
                Style = ProgressBarStyle.Continuous,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            grpQuery.Controls.Add(prgExecution);

            mainPanel.Controls.Add(grpQuery);  // Add to mainPanel instead of this
            currentY = grpQuery.Bottom + spacing;

            // Statistics Panel
            pnlStatistics = new Panel
            {
                Location = new Point(groupPadding, currentY),
                Width = totalWidth - groupPadding * 2,
                Height = 70,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(250, 250, 250),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblStatsTitle = new Label
            {
                Text = "📊 Session Statistics",
                Location = new Point(12, 8),
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold)
            };
            pnlStatistics.Controls.Add(lblStatsTitle);

            lblStatsSuccessCount = new Label
            {
                Text = "✓ Success: 0",
                Location = new Point(12, 35),
                AutoSize = true,
                ForeColor = Color.DarkGreen,
                Font = new Font(Font.FontFamily, Font.Size + 0.5f, FontStyle.Regular)
            };
            pnlStatistics.Controls.Add(lblStatsSuccessCount);

            lblStatsErrorCount = new Label
            {
                Text = "✗ Errors: 0",
                Location = new Point(160, 35),
                AutoSize = true,
                ForeColor = Color.DarkRed,
                Font = new Font(Font.FontFamily, Font.Size + 0.5f, FontStyle.Regular)
            };
            pnlStatistics.Controls.Add(lblStatsErrorCount);

            lblStatsAvgDuration = new Label
            {
                Text = "⏱ Avg Time: 0.000s",
                Location = new Point(310, 35),
                AutoSize = true,
                ForeColor = Color.DarkBlue,
                Font = new Font(Font.FontFamily, Font.Size + 0.5f, FontStyle.Regular)
            };
            pnlStatistics.Controls.Add(lblStatsAvgDuration);

            mainPanel.Controls.Add(pnlStatistics);  // Add to mainPanel instead of this
            currentY = pnlStatistics.Bottom + spacing;

            // Execution Logs Group
            grpLogs = new GroupBox
            {
                Text = "Execution Logs",
                Location = new Point(groupPadding, currentY),
                Width = totalWidth,
                Height = 280,  // Increased from 200 to give more space for logs
                Padding = new Padding(groupPadding),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            // Search/Filter box
            txtLogSearch = new TextBox
            {
                Location = new Point(groupPadding, 22),
                Width = 210,
                PlaceholderText = "🔍 Search logs..."
            };
            txtLogSearch.TextChanged += TxtLogSearch_TextChanged;
            toolTip.SetToolTip(txtLogSearch, "Type to filter logs by any column");
            grpLogs.Controls.Add(txtLogSearch);

            // Filter button
            btnFilterLogs = CreateStyledButton("🔽 Filter", txtLogSearch.Right + 8, 20, 90, buttonHeight, false);
            btnFilterLogs.Click += BtnFilterLogs_Click;
            toolTip.SetToolTip(btnFilterLogs, "Show filter options");
            grpLogs.Controls.Add(btnFilterLogs);

            // Export logs button
            btnExportLogs = CreateStyledButton("E&xport", grpLogs.Width - 200 - groupPadding, 20, 90, buttonHeight, false);
            btnExportLogs.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExportLogs.Click += ExportLogs_Click;
            grpLogs.Controls.Add(btnExportLogs);

            // Clear logs button
            btnClearLogs = CreateStyledButton("C&lear", grpLogs.Width - 100 - groupPadding, 20, 90, buttonHeight, false);
            btnClearLogs.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClearLogs.Click += (s, e) =>
                {
                    dgvLogs.Rows.Clear();
                    totalRowsAffected = 0;
                    lblTotalAffected.Text = "Total Rows Affected: 0";
                    lblExecutionTime.Text = "Execution Time: 00:00:00";
                    ResetStatistics();
                    UpdateStatusLabel("Logs cleared");
                };
            grpLogs.Controls.Add(btnClearLogs);

            // Add total affected rows label
            lblTotalAffected = new Label
            {
                Text = "Total Rows Affected: 0",
                Location = new Point(groupPadding, 58),
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold)
            };
            grpLogs.Controls.Add(lblTotalAffected);

            // Add execution time label
            lblExecutionTime = new Label
            {
                Text = "Execution Time: 00:00:00",
                Location = new Point(lblTotalAffected.Right + 50, 58),
                AutoSize = true,
                Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold)
            };
            grpLogs.Controls.Add(lblExecutionTime);

            // Context menu for DataGridView
            contextMenuLogs = new ContextMenuStrip();
            var menuCopyRow = new ToolStripMenuItem("Copy Row", null, (s, e) => CopySelectedRow());
            var menuCopyCell = new ToolStripMenuItem("Copy Cell", null, (s, e) => CopySelectedCell());
            var menuCopyAll = new ToolStripMenuItem("Copy All Logs", null, (s, e) => CopyAllLogs());
            contextMenuLogs.Items.AddRange(new ToolStripItem[] { menuCopyRow, menuCopyCell, new ToolStripSeparator(), menuCopyAll });

            // Enhanced DataGridView initialization
            dgvLogs = new DataGridView
            {
                Location = new Point(groupPadding, 83),
                Width = grpLogs.Width - (groupPadding * 3),
                Height = grpLogs.Height - 103,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                GridColor = Color.LightGray,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(250, 250, 250) },
                EnableHeadersVisualStyles = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ContextMenuStrip = contextMenuLogs
            };

            // Enhanced column configuration
            var timeCol = new DataGridViewTextBoxColumn
            {
                Name = "Time",
                HeaderText = "Time",
                Width = 80,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "HH:mm:ss.fff"
                }
            };

            var durationCol = new DataGridViewTextBoxColumn
            {
                Name = "Duration",
                HeaderText = "Duration",
                Width = 90,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            };

            var dbCol = new DataGridViewTextBoxColumn
            {
                Name = "Database",
                HeaderText = "Database",
                Width = 120,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Padding = new Padding(4, 0, 0, 0)
                }
            };

            var typeCol = new DataGridViewTextBoxColumn
            {
                Name = "Type",
                HeaderText = "Type",
                Width = 70
            };

            var messageCol = new DataGridViewTextBoxColumn
            {
                Name = "Message",
                HeaderText = "Message",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Padding = new Padding(4, 0, 0, 0),
                    WrapMode = DataGridViewTriState.True
                }
            };

            dgvLogs.Columns.AddRange(new DataGridViewColumn[]
            {
                timeCol,
                durationCol,
                dbCol,
                typeCol,
                messageCol
            });

            // Set column header style
            dgvLogs.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(240, 240, 240),
                ForeColor = Color.Black,
                Font = new Font(dgvLogs.Font, FontStyle.Bold),
                Padding = new Padding(4),
                SelectionBackColor = Color.FromArgb(240, 240, 240)
            };

            dgvLogs.CellFormatting += DgvLogs_CellFormatting;
            grpLogs.Controls.Add(dgvLogs);
            mainPanel.Controls.Add(grpLogs);  // Add to mainPanel instead of this

            // Add some bottom padding to ensure last section is fully visible when scrolled
            mainPanel.Padding = new Padding(15, 15, 15, 40);

            // Add Status Strip directly to form (not to mainPanel)
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel("Ready")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            statusDatabaseCount = new ToolStripDropDownButton("📁 Databases: 0");
            statusStrip.Items.Add(statusLabel);
            statusStrip.Items.Add(statusDatabaseCount);
            this.Controls.Add(statusStrip);  //             // Handle resizing of the mainPanel to dynamically stretch GroupBoxes and prevent empty right side
            mainPanel.Resize += (s, e) =>
            {
                int newWidth = mainPanel.ClientSize.Width - (groupPadding * 2) - 10;
                if (newWidth > 400)
                {
                    grpConnection.Width = newWidth;
                    grpQuery.Width = newWidth;
                    pnlStatistics.Width = newWidth;
                    grpLogs.Width = newWidth;
                }
            };

            // Handle stretching 2-column layout of Connection Info controls to match window size nicely
            grpConnection.Resize += (s, e) =>
            {
                int totalConnWidth = grpConnection.Width - (groupPadding * 2) - columnSpacing - 10;
                int colWidth = totalConnWidth / 2;
                int col1X_new = groupPadding;
                int col2X_new = groupPadding + colWidth + columnSpacing;
                int controlWidth_new = colWidth - labelWidth;

                // Move Row 1 (Profile)
                lblProfile.Left = col1X_new;
                cmbProfiles.Left = col1X_new + labelWidth;
                int profileWidth_new = totalConnWidth - labelWidth - 145;
                cmbProfiles.Width = profileWidth_new;
                btnSaveProfile.Left = cmbProfiles.Right + 8;
                btnDeleteProfile.Left = btnSaveProfile.Right + 5;

                // Move Row 2 (Host & Port)
                lblHost.Left = col1X_new;
                txtHost.Left = col1X_new + labelWidth;
                txtHost.Width = controlWidth_new;

                lblPort.Left = col2X_new;
                txtPort.Left = col2X_new + labelWidth;
                txtPort.Width = controlWidth_new;

                // Move Row 3 (User & Password)
                lblUser.Left = col1X_new;
                txtUser.Left = col1X_new + labelWidth;
                txtUser.Width = controlWidth_new;
 
                lblPassword.Left = col2X_new;
                txtPassword.Left = col2X_new + labelWidth;
                txtPassword.Width = controlWidth_new - 38;
                btnTogglePassword.Left = txtPassword.Right + 2;

                // Move Row 4 (Buttons) - Right align to match the grid layout
                btnTestConnection.Left = grpConnection.Width - groupPadding - 10 - btnTestConnection.Width;
                btnSaveConn.Left = btnTestConnection.Left - 12 - btnSaveConn.Width;
            };
 
            // Handle equal width resizing of Execute and Cancel buttons
            grpQuery.Resize += (s, e) =>
            {
                int newQueryControlWidth = grpQuery.Width - (groupPadding * 2) - queryLabelWidth - 10;
                int newExecButtonWidth = (newQueryControlWidth - 8) / 2;
                btnExecute.Width = newExecButtonWidth;
                btnCancel.Width = newExecButtonWidth;
                btnCancel.Left = btnExecute.Right + 8;
            };
        }

        // Helper methods
        private void AddLabelAndTextBox(Control container, string labelText, ref Label label,
     ref TextBox textBox, int x, int y, int labelWidth, int textBoxWidth)
        {
            label = new Label
            {
                Text = labelText,
                Location = new Point(x, y),
                Width = labelWidth,
                TextAlign = ContentAlignment.MiddleRight
            };
            container.Controls.Add(label);

            textBox = new TextBox
            {
                Location = new Point(labelWidth + x, y),
                Width = textBoxWidth,
                Height = 24,
                BorderStyle = BorderStyle.FixedSingle
            };
            container.Controls.Add(textBox);
        }

        private Button CreateStyledButton(string text, int left, int top, int width, int height, bool isPrimary = false)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(left, top),
                Width = width,
                Height = height,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI", 9)
            };

            if (isPrimary)
            {
                btn.BackColor = Color.FromArgb(0, 120, 212);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(0, 84, 163);
            }
            else
            {
                btn.BackColor = Color.FromArgb(245, 245, 245);
                btn.ForeColor = Color.Black;
                btn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            }

            return btn;
        }

        private Button CreateIconButton(string text, int left, int top, int width, bool isPrimary = false)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(left, top),
                Width = width,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleCenter
            };

            if (isPrimary)
            {
                btn.BackColor = Color.FromArgb(0, 120, 212);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(0, 84, 163);
            }
            else
            {
                btn.BackColor = Color.FromArgb(245, 245, 245);
                btn.ForeColor = Color.Black;
                btn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            }

            return btn;
        }

        // Event handlers
        private void BtnCollapseConnection_Click(object sender, EventArgs e)
        {
            isConnectionCollapsed = !isConnectionCollapsed;
            var grpConnection = (GroupBox)btnCollapseConnection.Parent;

            if (isConnectionCollapsed)
            {
                grpConnection.Height = 40;
                btnCollapseConnection.Text = "▼";
                toolTip.SetToolTip(btnCollapseConnection, "Expand section");
            }
            else
            {
                grpConnection.Height = 180;  // Updated from 255 to 180 for 2-column layout
                btnCollapseConnection.Text = "▲";
                toolTip.SetToolTip(btnCollapseConnection, "Collapse section");
            }

            AdjustLayoutAfterCollapse();
        }

        private void AdjustLayoutAfterCollapse()
        {
            var grpConnection = this.Controls.OfType<GroupBox>().FirstOrDefault(g => g.Text == "Connection Info");
            var grpQuery = this.Controls.OfType<GroupBox>().FirstOrDefault(g => g.Text == "Query Execution");
            var pnlStats = this.Controls.OfType<Panel>().FirstOrDefault();
            var grpLogs = this.Controls.OfType<GroupBox>().FirstOrDefault(g => g.Text == "Execution Logs");

            if (grpConnection != null && grpQuery != null)
            {
                grpQuery.Top = grpConnection.Bottom + 12;
                if (pnlStats != null)
                {
                    pnlStats.Top = grpQuery.Bottom + 12;
                    if (grpLogs != null)
                    {
                        grpLogs.Top = pnlStats.Bottom + 12;
                    }
                }
            }
        }

        // Connection Settings Management
        private void LoadConnectionSettings()
        {
            try
            {
                if (File.Exists(ConnSettingsFile))
                {
                    var json = File.ReadAllText(ConnSettingsFile);
                    using var document = JsonDocument.Parse(json);
                    var root = document.RootElement;

                    if (root.TryGetProperty("host", out var hostElement))
                        host = hostElement.GetString() ?? "localhost";

                    if (root.TryGetProperty("user", out var userElement))
                        user = userElement.GetString() ?? "postgres";

                    if (root.TryGetProperty("password", out var passwordElement))
                        password = passwordElement.GetString() ?? "";

                    if (root.TryGetProperty("port", out var portElement))
                    {
                        if (portElement.ValueKind == JsonValueKind.Number)
                            port = portElement.GetInt32();
                        else if (portElement.ValueKind == JsonValueKind.String)
                            port = int.TryParse(portElement.GetString(), out int p) ? p : 5432;
                    }

                    txtHost.Text = host;
                    txtPort.Text = port.ToString();
                    txtUser.Text = user;
                    txtPassword.Text = password;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load connection settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveConnectionSettings()
        {
            try
            {
                var settings = new Dictionary<string, object>
                {
                    ["host"] = txtHost.Text,
                    ["port"] = int.TryParse(txtPort.Text, out int p) ? p : 5432,
                    ["user"] = txtUser.Text,
                    ["password"] = txtPassword.Text
                };
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConnSettingsFile, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save connection settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Profile Management
        private void LoadProfiles()
        {
            try
            {
                if (File.Exists(ProfilesFile))
                {
                    var json = File.ReadAllText(ProfilesFile);
                    connectionProfiles = JsonSerializer.Deserialize<Dictionary<string, ConnectionProfile>>(json) ?? new Dictionary<string, ConnectionProfile>();
                    RefreshProfilesComboBox();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load profiles: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveProfiles()
        {
            try
            {
                var json = JsonSerializer.Serialize(connectionProfiles, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ProfilesFile, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save profiles: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshProfilesComboBox()
        {
            cmbProfiles.Items.Clear();
            foreach (var profile in connectionProfiles.Keys)
            {
                cmbProfiles.Items.Add(profile);
            }
        }

        // Query History Management
        private void LoadQueryHistory()
        {
            try
            {
                if (File.Exists(QueryHistoryFile))
                {
                    var json = File.ReadAllText(QueryHistoryFile);
                    queryHistory = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
                    RefreshQueryHistoryComboBox();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load query history: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveQueryHistory()
        {
            try
            {
                if (queryHistory.Count > 20)
                {
                    queryHistory = queryHistory.TakeLast(20).ToList();
                }
                var json = JsonSerializer.Serialize(queryHistory, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(QueryHistoryFile, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save query history: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshQueryHistoryComboBox()
        {
            cmbQueryHistory.Items.Clear();
            foreach (var query in queryHistory.TakeLast(20).Reverse())
            {
                var displayText = query.Length > 50 ? query.Substring(0, 50) + "..." : query;
                cmbQueryHistory.Items.Add(displayText);
            }
        }

        private void AddToQueryHistory(string query)
        {
            if (!string.IsNullOrWhiteSpace(query))
            {
                queryHistory.Add(query);
                SaveQueryHistory();
                RefreshQueryHistoryComboBox();
            }
        }

        // Event Handlers
        private void BtnSaveConn_Click(object sender, EventArgs e)
        {
            host = txtHost.Text;
            user = txtUser.Text;
            password = txtPassword.Text;
            if (int.TryParse(txtPort.Text, out int portValue))
            {
                port = portValue;
            }

            SaveConnectionSettings();
            MessageBox.Show("Connection settings saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task TestConnectionAsync()
        {
            try
            {
                btnTestConnection.Enabled = false;
                btnTestConnection.Text = "Testing...";
                UpdateStatusLabel("Testing connection...");

                var connString = $"Host={txtHost.Text};Port={txtPort.Text};Username={txtUser.Text};Password={txtPassword.Text};Database=postgres;";
                using (var conn = new NpgsqlConnection(connString))
                {
                    await conn.OpenAsync();
                    MessageBox.Show("Connection successful!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UpdateStatusLabel("Connection test successful");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatusLabel("Connection test failed");
            }
            finally
            {
                btnTestConnection.Enabled = true;
                btnTestConnection.Text = "&Test Connection";
            }
        }

        private void BtnTogglePassword_Click(object sender, EventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;
            txtPassword.UseSystemPasswordChar = !isPasswordVisible;
 
            if (isPasswordVisible)
            {
                btnTogglePassword.Text = "🙈";
                btnTogglePassword.BackColor = Color.FromArgb(255, 245, 230);
                toolTip.SetToolTip(btnTogglePassword, "Click to hide password");
            }
            else
            {
                btnTogglePassword.Text = "👁";
                btnTogglePassword.BackColor = Color.FromArgb(240, 240, 240);
                toolTip.SetToolTip(btnTogglePassword, "Click to show password");
            }
        }

        private void BtnSaveProfile_Click(object sender, EventArgs e)
        {
            var profileName = Microsoft.VisualBasic.Interaction.InputBox("Enter profile name:", "Save Profile", "");
            if (!string.IsNullOrWhiteSpace(profileName))
            {
                var profile = new ConnectionProfile
                {
                    Name = profileName,
                    Host = txtHost.Text,
                    Port = int.TryParse(txtPort.Text, out int p) ? p : 5432,
                    User = txtUser.Text,
                    Password = txtPassword.Text
                };
                connectionProfiles[profileName] = profile;
                SaveProfiles();
                RefreshProfilesComboBox();
                cmbProfiles.SelectedItem = profileName;
                MessageBox.Show("Profile saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnDeleteProfile_Click(object sender, EventArgs e)
        {
            if (cmbProfiles.SelectedItem != null)
            {
                var profileName = cmbProfiles.SelectedItem.ToString();
                if (MessageBox.Show($"Delete profile '{profileName}'?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    connectionProfiles.Remove(profileName);
                    SaveProfiles();
                    RefreshProfilesComboBox();
                    MessageBox.Show("Profile deleted successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void CmbProfiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbProfiles.SelectedItem != null)
            {
                var profileName = cmbProfiles.SelectedItem.ToString();
                if (connectionProfiles.TryGetValue(profileName, out var profile))
                {
                    txtHost.Text = profile.Host;
                    txtPort.Text = profile.Port.ToString();
                    txtUser.Text = profile.User;
                    txtPassword.Text = profile.Password;
                }
            }
        }

        private void BtnLoadHistory_Click(object sender, EventArgs e)
        {
            if (cmbQueryHistory.SelectedIndex >= 0)
            {
                var selectedIndex = cmbQueryHistory.SelectedIndex;
                var actualIndex = queryHistory.Count - 1 - selectedIndex;
                if (actualIndex >= 0 && actualIndex < queryHistory.Count)
                {
                    txtQuery.Text = queryHistory[actualIndex];
                }
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "SQL Files (*.sql)|*.sql|All Files (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtFile.Text = ofd.FileName;
                    LoadSqlFile(ofd.FileName);
                }
            }
        }

        private void LoadSqlFile(string filePath)
        {
            try
            {
                txtQuery.Text = File.ReadAllText(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load SQL file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnExecute_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtQuery.Text))
            {
                MessageBox.Show("Please enter a query.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDbPattern.Text))
            {
                MessageBox.Show("Please enter a database pattern.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnExecute.Enabled = false;
                btnCancel.Enabled = true;
                cancellationTokenSource = new CancellationTokenSource();

                AddToQueryHistory(txtQuery.Text);
                totalRowsAffected = 0;
                var startTime = DateTime.Now;

                await ExecuteQueryOnDatabasesAsync(txtQuery.Text, txtDbPattern.Text, chkRollback.Checked, cancellationTokenSource.Token);

                var duration = DateTime.Now - startTime;
                lblExecutionTime.Text = $"Execution Time: {duration:hh\\:mm\\:ss}";
                UpdateStatusLabel("Execution completed");
            }
            catch (OperationCanceledException)
            {
                UpdateStatusLabel("Execution cancelled");
                LogMessage("INFO", "Execution was cancelled by user", "");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during execution: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatusLabel("Execution failed");
            }
            finally
            {
                btnExecute.Enabled = true;
                btnCancel.Enabled = false;
                cancellationTokenSource?.Dispose();
                cancellationTokenSource = null;
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            cancellationTokenSource?.Cancel();
            btnCancel.Enabled = false;
        }

        private async Task ExecuteQueryOnDatabasesAsync(string query, string dbPattern, bool rollbackOnError, CancellationToken cancellationToken)
        {
            var databases = await GetMatchingDatabasesAsync(dbPattern);

            if (databases.Count == 0)
            {
                MessageBox.Show("No databases match the specified pattern.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            prgExecution.Maximum = databases.Count;
            prgExecution.Value = 0;

            foreach (var db in databases)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var dbStartTime = DateTime.Now;
                try
                {
                    await ExecuteQueryOnDatabaseAsync(db, query, rollbackOnError);
                    var duration = DateTime.Now - dbStartTime;
                    successCount++;
                    executionDurations.Add(duration);
                    UpdateStatistics();
                }
                catch (Exception ex)
                {
                    var duration = DateTime.Now - dbStartTime;
                    errorCount++;
                    executionDurations.Add(duration);
                    LogMessage("ERROR", ex.Message, db, duration);
                    UpdateStatistics();
                }

                prgExecution.Value++;
            }
        }

        private async Task<List<string>> GetMatchingDatabasesAsync(string pattern)
        {
            var databases = new List<string>();
            try
            {
                var connString = $"Host={txtHost.Text};Port={txtPort.Text};Username={txtUser.Text};Password={txtPassword.Text};Database=postgres;";
                using (var conn = new NpgsqlConnection(connString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new NpgsqlCommand("SELECT datname FROM pg_database WHERE datistemplate = false;", conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        var regex = new Regex(pattern);
                        while (await reader.ReadAsync())
                        {
                            var dbName = reader.GetString(0);
                            if (regex.IsMatch(dbName))
                            {
                                databases.Add(dbName);
                            }
                        }
                    }
                }
                statusDatabaseCount.Text = $"📁 Databases: {databases.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to retrieve databases: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return databases;
        }

        private async Task ExecuteQueryOnDatabaseAsync(string database, string query, bool rollbackOnError)
        {
            var connString = $"Host={txtHost.Text};Port={txtPort.Text};Username={txtUser.Text};Password={txtPassword.Text};Database={database};";
            using (var conn = new NpgsqlConnection(connString))
            {
                await conn.OpenAsync();
                using (var transaction = await conn.BeginTransactionAsync())
                {
                    try
                    {
                        var queryWithParams = query;
                        if (numBatchSize != null && query.Contains("@batchSize"))
                        {
                            queryWithParams = query.Replace("@batchSize", numBatchSize.Value.ToString());
                        }
                        using (var cmd = new NpgsqlCommand(queryWithParams, conn, transaction))
                        {
                            var rowsAffected = await cmd.ExecuteNonQueryAsync();
                            totalRowsAffected += rowsAffected;
                            lblTotalAffected.Text = $"Total Rows Affected: {totalRowsAffected}";

                            await transaction.CommitAsync();
                            LogMessage("SUCCESS", $"Rows affected: {rowsAffected}", database);
                        }
                    }
                    catch (Exception ex)
                    {
                        if (rollbackOnError)
                        {
                            await transaction.RollbackAsync();
                            LogMessage("ERROR", $"Rolled back: {ex.Message}", database);
                        }
                        throw;
                    }
                }
            }
        }

        private void LogMessage(string type, string message, string database, TimeSpan? duration = null)
        {
            if (dgvLogs.InvokeRequired)
            {
                dgvLogs.Invoke(() => LogMessage(type, message, database, duration));
                return;
            }

            var durationText = duration.HasValue ? $"{duration.Value.TotalSeconds:F3}s" : "";
            dgvLogs.Rows.Add(DateTime.Now, durationText, database, type, message);
            dgvLogs.FirstDisplayedScrollingRowIndex = dgvLogs.Rows.Count - 1;
        }

        private void DgvLogs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvLogs.Columns[e.ColumnIndex].Name == "Type")
            {
                var row = dgvLogs.Rows[e.RowIndex];
                var typeCell = row.Cells["Type"].Value?.ToString();

                switch (typeCell)
                {
                    case "SUCCESS":
                        row.DefaultCellStyle.BackColor = Color.FromArgb(230, 255, 230);
                        row.DefaultCellStyle.ForeColor = Color.DarkGreen;
                        break;
                    case "ERROR":
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                        row.DefaultCellStyle.ForeColor = Color.DarkRed;
                        break;
                    case "INFO":
                        row.DefaultCellStyle.BackColor = Color.FromArgb(230, 240, 255);
                        row.DefaultCellStyle.ForeColor = Color.DarkBlue;
                        break;
                }
            }
        }

        private void TxtLogSearch_TextChanged(object sender, EventArgs e)
        {
            var searchText = txtLogSearch.Text.ToLower();
            foreach (DataGridViewRow row in dgvLogs.Rows)
            {
                var visible = false;
                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (cell.Value?.ToString().ToLower().Contains(searchText) == true)
                    {
                        visible = true;
                        break;
                    }
                }
                row.Visible = visible || string.IsNullOrWhiteSpace(searchText);
            }
        }

        private void BtnFilterLogs_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Filter options feature coming soon!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ExportLogs_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV Files (*.csv)|*.csv|Text Files (*.txt)|*.txt";
                sfd.FileName = $"QueryLogs_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine("Time,Duration,Database,Type,Message");

                        foreach (DataGridViewRow row in dgvLogs.Rows)
                        {
                            var values = new List<string>();
                            foreach (DataGridViewCell cell in row.Cells)
                            {
                                var value = cell.Value?.ToString() ?? "";
                                values.Add($"\"{value.Replace("\"", "\"\"")}\"");
                            }
                            sb.AppendLine(string.Join(",", values));
                        }

                        File.WriteAllText(sfd.FileName, sb.ToString());
                        MessageBox.Show("Logs exported successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to export logs: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void CopySelectedRow()
        {
            if (dgvLogs.SelectedRows.Count > 0)
            {
                var row = dgvLogs.SelectedRows[0];
                var values = new List<string>();
                foreach (DataGridViewCell cell in row.Cells)
                {
                    values.Add(cell.Value?.ToString() ?? "");
                }
                Clipboard.SetText(string.Join("\t", values));
            }
        }

        private void CopySelectedCell()
        {
            if (dgvLogs.SelectedCells.Count > 0)
            {
                Clipboard.SetText(dgvLogs.SelectedCells[0].Value?.ToString() ?? "");
            }
        }

        private void CopyAllLogs()
        {
            var sb = new StringBuilder();
            foreach (DataGridViewRow row in dgvLogs.Rows)
            {
                var values = new List<string>();
                foreach (DataGridViewCell cell in row.Cells)
                {
                    values.Add(cell.Value?.ToString() ?? "");
                }
                sb.AppendLine(string.Join("\t", values));
            }
            if (sb.Length > 0)
            {
                Clipboard.SetText(sb.ToString());
            }
        }

        private void UpdateStatistics()
        {
            if (lblStatsSuccessCount.InvokeRequired)
            {
                lblStatsSuccessCount.Invoke(() => UpdateStatistics());
                return;
            }

            lblStatsSuccessCount.Text = $"✓ Success: {successCount}";
            lblStatsErrorCount.Text = $"✗ Errors: {errorCount}";

            if (executionDurations.Count > 0)
            {
                var avgDuration = executionDurations.Average(d => d.TotalSeconds);
                lblStatsAvgDuration.Text = $"⏱ Avg Time: {avgDuration:F3}s";
            }
        }

        private void ResetStatistics()
        {
            successCount = 0;
            errorCount = 0;
            executionDurations.Clear();
            UpdateStatistics();
        }

        private void UpdateStatusLabel(string message)
        {
            if (statusLabel.Owner?.InvokeRequired == true)
            {
                statusLabel.Owner.Invoke(() => statusLabel.Text = message);
            }
            else
            {
                statusLabel.Text = message;
            }
        }

        // Drag and Drop handlers
        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && files[0].EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                {
                    txtFile.Text = files[0];
                    LoadSqlFile(files[0]);
                }
            }
        }

        private void TxtQuery_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void TxtQuery_DragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && files[0].EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                {
                    LoadSqlFile(files[0]);
                }
            }
        }

        private async void BtnPreviewDatabases_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDbPattern.Text))
            {
                MessageBox.Show("Please enter a database pattern to preview.", "Pattern Required",
             MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnPreviewDatabases.Enabled = false;
                btnPreviewDatabases.Text = "Loading...";
                UpdateStatusLabel("Fetching matching databases...");

                var databases = await GetMatchingDatabasesAsync(txtDbPattern.Text);

                lstMatchingDatabases.Items.Clear();

                if (databases.Count == 0)
                {
                    lblMatchingDatabases.Text = "Matching Databases: (0)";
                    lblMatchingDatabases.ForeColor = Color.DarkRed;
                    lblMatchingDatabases.Visible = true;
                    lstMatchingDatabases.Visible = false;
                    MessageBox.Show("No databases match the specified pattern.", "No Matches",
                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UpdateStatusLabel("No matching databases found");
                }
                else
                {
                    lblMatchingDatabases.Text = $"Matching Databases: ({databases.Count})";
                    lblMatchingDatabases.ForeColor = Color.DarkGreen;
                    lblMatchingDatabases.Visible = true;
                    lstMatchingDatabases.Visible = true;

                    foreach (var db in databases)
                    {
                        lstMatchingDatabases.Items.Add(db);
                    }

                    UpdateStatusLabel($"Found {databases.Count} matching database(s)");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to preview databases: {ex.Message}", "Error",
         MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatusLabel("Preview failed");
            }
            finally
            {
                btnPreviewDatabases.Enabled = true;
                btnPreviewDatabases.Text = "🔍 Preview";
            }
        }
    }
}
