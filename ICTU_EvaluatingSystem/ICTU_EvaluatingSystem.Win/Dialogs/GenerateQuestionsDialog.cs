using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace ICTU_EvaluatingSystem.Win.Dialogs
{
    /// <summary>
    /// Popup dialog cho giảng viên nhập tham số trước khi sinh câu hỏi bằng AI.
    /// Cho phép chọn: số câu, thời gian làm bài, và dạng câu hỏi.
    /// </summary>
    public class GenerateQuestionsDialog : XtraForm
    {
        // ── Controls ─────────────────────────────────────────────────────
        private LabelControl lblTitle;
        private LabelControl lblCount;
        private SpinEdit spinCount;
        private LabelControl lblDuration;
        private SpinEdit spinDuration;
        private LabelControl lblType;
        private ComboBoxEdit cmbType;
        private LabelControl lblCLO;
        private TextEdit txtCLO;
        private LabelControl lblDifficulty;
        private ComboBoxEdit cmbDifficulty;
        private SimpleButton btnGenerate;
        private SimpleButton btnCancel;
        private PanelControl panelHeader;

        // ── Result Properties ─────────────────────────────────────────────
        public int QuestionCount { get; private set; } = 5;
        public int DurationMinutes { get; private set; } = 60;
        public string QuestionTypeName { get; private set; } = "Essay";
        public string CLO { get; private set; } = "";
        public int DifficultyLevel { get; private set; } = 2;

        public GenerateQuestionsDialog()
        {
            InitializeComponent();
            StyleDialog();
        }

        private void InitializeComponent()
        {
            this.Text = "🤖 Sinh câu hỏi bằng AI";
            this.Size = new Size(480, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Font = new Font("Segoe UI", 9.5f);

            // ── Header ────────────────────────────────────────────────────
            panelHeader = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(37, 99, 235)
            };

            lblTitle = new LabelControl
            {
                Text = "Cấu hình sinh câu hỏi AI",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(430, 40),
                Location = new Point(20, 12)
            };
            panelHeader.Controls.Add(lblTitle);

            // ── Body ──────────────────────────────────────────────────────
            int top = 80;
            int labelX = 20, controlX = 200, controlW = 240;

            // Số câu hỏi
            lblCount = new LabelControl { Text = "Số câu hỏi:", Location = new Point(labelX, top + 4), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            spinCount = new SpinEdit { Location = new Point(controlX, top), Size = new Size(controlW, 28), EditValue = 5 };
            spinCount.Properties.MinValue = 1;
            spinCount.Properties.MaxValue = 30;
            top += 45;

            // Thời gian làm bài
            lblDuration = new LabelControl { Text = "Thời gian (phút):", Location = new Point(labelX, top + 4), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            spinDuration = new SpinEdit { Location = new Point(controlX, top), Size = new Size(controlW, 28), EditValue = 60 };
            spinDuration.Properties.MinValue = 5;
            spinDuration.Properties.MaxValue = 300;
            top += 45;

            // Dạng câu hỏi
            lblType = new LabelControl { Text = "Dạng câu hỏi:", Location = new Point(labelX, top + 4), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            cmbType = new ComboBoxEdit { Location = new Point(controlX, top), Size = new Size(controlW, 28) };
            cmbType.Properties.Items.AddRange(new[] { "Tự luận (Essay)", "Trắc nghiệm (Multiple Choice)" });
            cmbType.EditValue = "Tự luận (Essay)";
            cmbType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            top += 45;

            // Chuẩn đầu ra (CLO)
            lblCLO = new LabelControl { Text = "Chuẩn đầu ra (CLO):", Location = new Point(labelX, top + 4), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            txtCLO = new TextEdit { Location = new Point(controlX, top), Size = new Size(controlW, 28) };
            txtCLO.Properties.NullValuePrompt = "VD: CLO1, CLO2 (tùy chọn)";
            top += 45;

            // Độ khó
            lblDifficulty = new LabelControl { Text = "Độ khó:", Location = new Point(labelX, top + 4), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(170, 22) };
            cmbDifficulty = new ComboBoxEdit { Location = new Point(controlX, top), Size = new Size(controlW, 28) };
            cmbDifficulty.Properties.Items.AddRange(new[] { "1 - Dễ", "2 - Trung bình", "3 - Khó" });
            cmbDifficulty.EditValue = "2 - Trung bình";
            cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            top += 55;

            // ── Buttons ───────────────────────────────────────────────────
            btnGenerate = new SimpleButton
            {
                Text = "🚀 Sinh câu hỏi",
                Location = new Point(controlX, top),
                Size = new Size(145, 36),
                DialogResult = DialogResult.OK
            };

            btnCancel = new SimpleButton
            {
                Text = "Hủy",
                Location = new Point(controlX + 155, top),
                Size = new Size(85, 36),
                DialogResult = DialogResult.Cancel
            };

            btnGenerate.Click += BtnGenerate_Click;

            // ── Add controls ──────────────────────────────────────────────
            this.Controls.AddRange(new Control[]
            {
                panelHeader,
                lblCount, spinCount,
                lblDuration, spinDuration,
                lblType, cmbType,
                lblCLO, txtCLO,
                lblDifficulty, cmbDifficulty,
                btnGenerate, btnCancel
            });

            this.AcceptButton = btnGenerate;
            this.CancelButton = btnCancel;
            this.Height = top + 80;
        }

        private void StyleDialog()
        {
            this.BackColor = Color.White;
            foreach (Control c in this.Controls)
            {
                if (c is LabelControl lbl) lbl.ForeColor = Color.FromArgb(30, 41, 59);
            }
            // Style generate button
            btnGenerate.Appearance.BackColor = Color.FromArgb(37, 99, 235);
            btnGenerate.Appearance.ForeColor = Color.White;
            btnGenerate.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnGenerate.LookAndFeel.UseDefaultLookAndFeel = false;
        }

        private void BtnGenerate_Click(object sender, EventArgs e)
        {
            QuestionCount = (int)(decimal)spinCount.EditValue;
            DurationMinutes = (int)(decimal)spinDuration.EditValue;

            string typeVal = cmbType.EditValue?.ToString() ?? "";
            QuestionTypeName = typeVal.Contains("Trắc nghiệm") ? "MultipleChoice" : "Essay";

            CLO = txtCLO.EditValue?.ToString()?.Trim() ?? "";

            string diffVal = cmbDifficulty.EditValue?.ToString() ?? "2";
            DifficultyLevel = diffVal.StartsWith("1") ? 1 : diffVal.StartsWith("3") ? 3 : 2;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
