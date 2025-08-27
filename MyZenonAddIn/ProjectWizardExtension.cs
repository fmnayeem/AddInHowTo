using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using NLog;
using Scada.AddIn.Contracts;
using MyZenonAddIn.Core;

namespace MyZenonAddIn
{
    /// <summary>
    /// ZENON Copy and Replace Wizard - Safely copies and modifies ZENON objects while preserving XML schema
    /// </summary>
    [AddInExtension("ZENON Copy & Replace Wizard", "Advanced wizard for copying and replacing ZENON objects with full XML schema preservation")]
    public class ProjectWizardExtension : IProjectWizardExtension
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private XmlCopyReplaceEngine _copyEngine;
        private VariableManager _variableManager;

        public void Run(IProject context, IBehavior behavior)
        {
            try
            {
                Logger.Info("Starting ZENON Copy & Replace Wizard");

                if (context == null)
                {
                    MessageBox.Show("No ZENON project context available!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Initialize managers
                _copyEngine = new XmlCopyReplaceEngine(context);
                _variableManager = new VariableManager(context);

                // Show the main wizard dialog
                using (var wizardForm = new CopyReplaceWizardForm(_copyEngine, _variableManager, context))
                {
                    var result = wizardForm.ShowDialog();
                    
                    if (result == DialogResult.OK)
                    {
                        Logger.Info("Wizard completed successfully");
                        MessageBox.Show("Copy and replace operation completed successfully!", 
                                      "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        Logger.Info("Wizard cancelled by user");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in ZENON Copy & Replace Wizard");
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Cleanup
                _variableManager?.Cleanup();
            }
        }
    }

    /// <summary>
    /// Main wizard form for copy and replace operations
    /// </summary>
    public partial class CopyReplaceWizardForm : Form
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly XmlCopyReplaceEngine _copyEngine;
        private readonly VariableManager _variableManager;
        private readonly IProject _project;
        
        private TabControl _tabControl;
        private Button _executeButton;
        private Button _cancelButton;
        private ProgressBar _progressBar;
        private Label _statusLabel;

        // Tab pages
        private TabPage _sourceSelectionTab;
        private TabPage _replacementRulesTab;
        private TabPage _targetConfigTab;
        private TabPage _previewTab;
        private TabPage _resultsTab;

        // Controls for source selection
        private ComboBox _objectTypeCombo;
        private ListBox _sourceObjectsList;
        private CheckBox _selectAllCheckBox;
        private TextBox _filterTextBox;

        // Controls for replacement rules
        private DataGridView _replacementRulesGrid;
        private Button _addRuleButton;
        private Button _removeRuleButton;
        private Button _importRulesButton;
        private Button _exportRulesButton;

        // Controls for target configuration
        private TextBox _targetPrefixTextBox;
        private CheckBox _preserveStructureCheckBox;
        private CheckBox _updateReferencesCheckBox;
        private CheckBox _generateNewGuidsCheckBox;

        // Controls for preview
        private RichTextBox _previewXmlTextBox;
        private Button _generatePreviewButton;

        // Controls for results
        private RichTextBox _resultsTextBox;
        private Button _exportResultsButton;

        public CopyReplaceWizardForm(XmlCopyReplaceEngine copyEngine, VariableManager variableManager, IProject project)
        {
            _copyEngine = copyEngine ?? throw new ArgumentNullException(nameof(copyEngine));
            _variableManager = variableManager ?? throw new ArgumentNullException(nameof(variableManager));
            _project = project ?? throw new ArgumentNullException(nameof(project));

            InitializeComponent();
            LoadSourceObjects();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            // Form properties
            this.Text = "ZENON Copy & Replace Wizard";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(700, 500);

            // Tab control
            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(10)
            };

            // Create tab pages
            CreateSourceSelectionTab();
            CreateReplacementRulesTab();
            CreateTargetConfigTab();
            CreatePreviewTab();
            CreateResultsTab();

            // Add tabs to control
            _tabControl.TabPages.Add(_sourceSelectionTab);
            _tabControl.TabPages.Add(_replacementRulesTab);
            _tabControl.TabPages.Add(_targetConfigTab);
            _tabControl.TabPages.Add(_previewTab);
            _tabControl.TabPages.Add(_resultsTab);

            // Bottom panel with buttons
            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                Padding = new Padding(10)
            };

            _statusLabel = new Label
            {
                Text = "Ready",
                AutoSize = true,
                Location = new Point(10, 15)
            };

            _progressBar = new ProgressBar
            {
                Visible = false,
                Location = new Point(10, 35),
                Width = 200
            };

            _cancelButton = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(610, 15),
                Size = new Size(75, 30)
            };

            _executeButton = new Button
            {
                Text = "Execute",
                Location = new Point(695, 15),
                Size = new Size(75, 30)
            };
            _executeButton.Click += ExecuteButton_Click;

            bottomPanel.Controls.Add(_statusLabel);
            bottomPanel.Controls.Add(_progressBar);
            bottomPanel.Controls.Add(_cancelButton);
            bottomPanel.Controls.Add(_executeButton);

            // Add controls to form
            this.Controls.Add(_tabControl);
            this.Controls.Add(bottomPanel);

            this.ResumeLayout();
        }

        private void CreateSourceSelectionTab()
        {
            _sourceSelectionTab = new TabPage("Source Selection");

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(10)
            };

            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            // Object type selection
            var objectTypeLabel = new Label { Text = "Object Type:", AutoSize = true };
            _objectTypeCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill
            };
            _objectTypeCombo.Items.AddRange(Enum.GetNames(typeof(ZenonObjectType)));
            _objectTypeCombo.SelectedIndex = 0;
            _objectTypeCombo.SelectedIndexChanged += ObjectTypeCombo_SelectedIndexChanged;

            // Filter
            var filterLabel = new Label { Text = "Filter:", AutoSize = true };
            _filterTextBox = new TextBox { Dock = DockStyle.Fill };
            _filterTextBox.TextChanged += FilterTextBox_TextChanged;

            // Select all checkbox
            _selectAllCheckBox = new CheckBox
            {
                Text = "Select All",
                AutoSize = true
            };
            _selectAllCheckBox.CheckedChanged += SelectAllCheckBox_CheckedChanged;

            // Source objects list
            var objectsLabel = new Label { Text = "Available Objects:", AutoSize = true };
            _sourceObjectsList = new ListBox
            {
                Dock = DockStyle.Fill,
                SelectionMode = SelectionMode.MultiExtended,
                Height = 300
            };

            // Add controls to layout
            mainPanel.Controls.Add(objectTypeLabel, 0, 0);
            mainPanel.Controls.Add(_objectTypeCombo, 1, 0);
            mainPanel.Controls.Add(filterLabel, 0, 1);
            mainPanel.Controls.Add(_filterTextBox, 1, 1);
            mainPanel.Controls.Add(_selectAllCheckBox, 0, 2);
            mainPanel.Controls.Add(objectsLabel, 0, 3);
            mainPanel.Controls.Add(_sourceObjectsList, 1, 3);

            _sourceSelectionTab.Controls.Add(mainPanel);
        }

        private void CreateReplacementRulesTab()
        {
            _replacementRulesTab = new TabPage("Replacement Rules");

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(10)
            };

            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 80));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

            // Rules grid
            _replacementRulesGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true
            };

            _replacementRulesGrid.Columns.Add("SearchPattern", "Search Pattern");
            _replacementRulesGrid.Columns.Add("ReplacePattern", "Replace Pattern");
            _replacementRulesGrid.Columns.Add("IsRegex", "Use Regex");
            _replacementRulesGrid.Columns["SearchPattern"].Width = 250;
            _replacementRulesGrid.Columns["ReplacePattern"].Width = 250;
            _replacementRulesGrid.Columns["IsRegex"].Width = 80;

            // Buttons panel
            var buttonsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight
            };

            _addRuleButton = new Button { Text = "Add Rule", Size = new Size(80, 30) };
            _addRuleButton.Click += AddRuleButton_Click;

            _removeRuleButton = new Button { Text = "Remove Rule", Size = new Size(100, 30) };
            _removeRuleButton.Click += RemoveRuleButton_Click;

            _importRulesButton = new Button { Text = "Import Rules", Size = new Size(100, 30) };
            _importRulesButton.Click += ImportRulesButton_Click;

            _exportRulesButton = new Button { Text = "Export Rules", Size = new Size(100, 30) };
            _exportRulesButton.Click += ExportRulesButton_Click;

            buttonsPanel.Controls.Add(_addRuleButton);
            buttonsPanel.Controls.Add(_removeRuleButton);
            buttonsPanel.Controls.Add(_importRulesButton);
            buttonsPanel.Controls.Add(_exportRulesButton);

            mainPanel.Controls.Add(_replacementRulesGrid, 0, 0);
            mainPanel.Controls.Add(buttonsPanel, 0, 1);

            _replacementRulesTab.Controls.Add(mainPanel);
        }

        private void CreateTargetConfigTab()
        {
            _targetConfigTab = new TabPage("Target Configuration");

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(10)
            };

            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            // Target prefix
            var prefixLabel = new Label { Text = "Target Prefix:", AutoSize = true };
            _targetPrefixTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = "Copy_"
            };

            // Options
            _preserveStructureCheckBox = new CheckBox
            {
                Text = "Preserve Object Structure",
                Checked = true,
                AutoSize = true
            };

            _updateReferencesCheckBox = new CheckBox
            {
                Text = "Update Internal References",
                Checked = true,
                AutoSize = true
            };

            _generateNewGuidsCheckBox = new CheckBox
            {
                Text = "Generate New GUIDs",
                Checked = true,
                AutoSize = true
            };

            // Add controls
            mainPanel.Controls.Add(prefixLabel, 0, 0);
            mainPanel.Controls.Add(_targetPrefixTextBox, 1, 0);
            mainPanel.Controls.Add(_preserveStructureCheckBox, 0, 1);
            mainPanel.SetColumnSpan(_preserveStructureCheckBox, 2);
            mainPanel.Controls.Add(_updateReferencesCheckBox, 0, 2);
            mainPanel.SetColumnSpan(_updateReferencesCheckBox, 2);
            mainPanel.Controls.Add(_generateNewGuidsCheckBox, 0, 3);
            mainPanel.SetColumnSpan(_generateNewGuidsCheckBox, 2);

            _targetConfigTab.Controls.Add(mainPanel);
        }

        private void CreatePreviewTab()
        {
            _previewTab = new TabPage("Preview");

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(10)
            };

            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _generatePreviewButton = new Button
            {
                Text = "Generate Preview",
                Size = new Size(120, 30)
            };
            _generatePreviewButton.Click += GeneratePreviewButton_Click;

            _previewXmlTextBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                Font = new Font("Courier New", 9)
            };

            mainPanel.Controls.Add(_generatePreviewButton, 0, 0);
            mainPanel.Controls.Add(_previewXmlTextBox, 0, 1);

            _previewTab.Controls.Add(mainPanel);
        }

        private void CreateResultsTab()
        {
            _resultsTab = new TabPage("Results");

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(10)
            };

            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            _resultsTextBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                Font = new Font("Courier New", 9)
            };

            _exportResultsButton = new Button
            {
                Text = "Export Results",
                Size = new Size(120, 30)
            };
            _exportResultsButton.Click += ExportResultsButton_Click;

            mainPanel.Controls.Add(_resultsTextBox, 0, 0);
            mainPanel.Controls.Add(_exportResultsButton, 0, 1);

            _resultsTab.Controls.Add(mainPanel);
        }

        private void LoadSourceObjects()
        {
            try
            {
                var objectType = (ZenonObjectType)Enum.Parse(typeof(ZenonObjectType), _objectTypeCombo.SelectedItem.ToString());
                var objects = GetObjectNames(objectType);

                _sourceObjectsList.Items.Clear();
                _sourceObjectsList.Items.AddRange(objects.ToArray());

                Logger.Debug($"Loaded {objects.Count} {objectType} objects");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error loading source objects");
                MessageBox.Show($"Error loading objects: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<string> GetObjectNames(ZenonObjectType objectType)
        {
            var names = new List<string>();

            try
            {
                switch (objectType)
                {
                    case ZenonObjectType.Variables:
                        names.AddRange(_project.VariableCollection.Cast<IVariable>().Select(v => v.Name));
                        break;

                    case ZenonObjectType.Screens:
                        names.AddRange(_project.ScreenCollection.Cast<object>().Select(s => s.ToString()));
                        break;

                    case ZenonObjectType.Functions:
                        names.AddRange(_project.FunctionCollection.Cast<object>().Select(f => f.ToString()));
                        break;

                    default:
                        Logger.Warn($"Object type {objectType} not yet implemented");
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Error getting {objectType} names");
            }

            return names;
        }

        #region Event Handlers

        private void ObjectTypeCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadSourceObjects();
        }

        private void FilterTextBox_TextChanged(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void SelectAllCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < _sourceObjectsList.Items.Count; i++)
            {
                _sourceObjectsList.SetSelected(i, _selectAllCheckBox.Checked);
            }
        }

        private void AddRuleButton_Click(object sender, EventArgs e)
        {
            _replacementRulesGrid.Rows.Add("", "", false);
        }

        private void RemoveRuleButton_Click(object sender, EventArgs e)
        {
            if (_replacementRulesGrid.SelectedRows.Count > 0)
            {
                _replacementRulesGrid.Rows.RemoveAt(_replacementRulesGrid.SelectedRows[0].Index);
            }
        }

        private void ImportRulesButton_Click(object sender, EventArgs e)
        {
            // Implementation for importing rules from file
            MessageBox.Show("Import rules functionality not yet implemented", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ExportRulesButton_Click(object sender, EventArgs e)
        {
            // Implementation for exporting rules to file
            MessageBox.Show("Export rules functionality not yet implemented", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void GeneratePreviewButton_Click(object sender, EventArgs e)
        {
            GeneratePreview();
        }

        private void ExportResultsButton_Click(object sender, EventArgs e)
        {
            // Implementation for exporting results
            MessageBox.Show("Export results functionality not yet implemented", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ExecuteButton_Click(object sender, EventArgs e)
        {
            ExecuteCopyReplace();
        }

        #endregion

        #region Helper Methods

        private void ApplyFilter()
        {
            var filter = _filterTextBox.Text.ToLower();
            var objectType = (ZenonObjectType)Enum.Parse(typeof(ZenonObjectType), _objectTypeCombo.SelectedItem.ToString());
            var allObjects = GetObjectNames(objectType);

            _sourceObjectsList.Items.Clear();

            var filteredObjects = string.IsNullOrEmpty(filter)
                ? allObjects
                : allObjects.Where(name => name.ToLower().Contains(filter));

            _sourceObjectsList.Items.AddRange(filteredObjects.ToArray());
        }

        private void GeneratePreview()
        {
            try
            {
                _statusLabel.Text = "Generating preview...";
                _progressBar.Visible = true;

                // Setup replacement rules
                SetupReplacementRules();

                // Get selected objects
                var selectedObjects = _sourceObjectsList.SelectedItems.Cast<string>().ToList();
                if (selectedObjects.Count == 0)
                {
                    MessageBox.Show("Please select at least one object to preview.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Export to XML
                var objectType = (ZenonObjectType)Enum.Parse(typeof(ZenonObjectType), _objectTypeCombo.SelectedItem.ToString());
                var sourceXml = _copyEngine.ExportObjectsToXml(objectType, obj => selectedObjects.Contains(obj.ToString()));

                // Apply replacement rules
                var result = _copyEngine.CopyAndReplaceObjects(sourceXml, _targetPrefixTextBox.Text, _preserveStructureCheckBox.Checked);

                // Display preview
                _previewXmlTextBox.Text = result.ProcessedXml?.ToString() ?? "No preview available";

                _statusLabel.Text = "Preview generated successfully";
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error generating preview");
                MessageBox.Show($"Error generating preview: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _statusLabel.Text = "Error generating preview";
            }
            finally
            {
                _progressBar.Visible = false;
            }
        }

        private void ExecuteCopyReplace()
        {
            try
            {
                _statusLabel.Text = "Executing copy and replace...";
                _progressBar.Visible = true;
                _executeButton.Enabled = false;

                // Setup replacement rules
                SetupReplacementRules();

                // Get selected objects
                var selectedObjects = _sourceObjectsList.SelectedItems.Cast<string>().ToList();
                if (selectedObjects.Count == 0)
                {
                    MessageBox.Show("Please select at least one object to copy.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Export to XML
                var objectType = (ZenonObjectType)Enum.Parse(typeof(ZenonObjectType), _objectTypeCombo.SelectedItem.ToString());
                var sourceXml = _copyEngine.ExportObjectsToXml(objectType, obj => selectedObjects.Contains(obj.ToString()));

                // Execute copy and replace
                var result = _copyEngine.CopyAndReplaceObjects(sourceXml, _targetPrefixTextBox.Text, _preserveStructureCheckBox.Checked);

                // Display results
                DisplayResults(result);

                // Switch to results tab
                _tabControl.SelectedTab = _resultsTab;

                if (result.Success)
                {
                    _statusLabel.Text = $"Successfully created {result.CreatedObjects.Count} objects";
                    this.DialogResult = DialogResult.OK;
                }
                else
                {
                    _statusLabel.Text = "Operation failed";
                    MessageBox.Show($"Operation failed: {result.ErrorMessage}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error executing copy and replace");
                MessageBox.Show($"Error executing operation: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _statusLabel.Text = "Operation failed";
            }
            finally
            {
                _progressBar.Visible = false;
                _executeButton.Enabled = true;
            }
        }

        private void SetupReplacementRules()
        {
            _copyEngine.ClearReplacementRules();

            foreach (DataGridViewRow row in _replacementRulesGrid.Rows)
            {
                if (row.Cells[0].Value != null && row.Cells[1].Value != null)
                {
                    var searchPattern = row.Cells[0].Value.ToString();
                    var replacePattern = row.Cells[1].Value.ToString();

                    if (!string.IsNullOrEmpty(searchPattern))
                    {
                        _copyEngine.AddReplacementRule(searchPattern, replacePattern);
                    }
                }
            }
        }

        private void DisplayResults(CopyReplaceResult result)
        {
            var resultsText = new StringBuilder();
            resultsText.AppendLine("=== ZENON Copy & Replace Results ===");
            resultsText.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            resultsText.AppendLine($"Success: {result.Success}");
            resultsText.AppendLine($"Duration: {result.Duration}");
            resultsText.AppendLine();

            if (result.Success)
            {
                resultsText.AppendLine($"Created Objects ({result.CreatedObjects.Count}):");
                foreach (var objectName in result.CreatedObjects)
                {
                    resultsText.AppendLine($"  - {objectName}");
                }
            }
            else
            {
                resultsText.AppendLine($"Error: {result.ErrorMessage}");
            }

            resultsText.AppendLine();
            resultsText.AppendLine("=== Processed XML ===");
            resultsText.AppendLine(result.ProcessedXml?.ToString() ?? "No XML available");

            _resultsTextBox.Text = resultsText.ToString();
        }

        #endregion
    }
}