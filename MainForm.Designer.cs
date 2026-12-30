namespace AgenteTucano
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null!;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            splitContainer1 = new SplitContainer();
            richChat = new RichTextBox();
            tableInferior = new TableLayoutPanel();
            txtEntrada = new TextBox();
            progressBar = new ProgressBar();
            tableRodape = new TableLayoutPanel();
            lblStatus = new Label();
            flowBotoes = new FlowLayoutPanel();
            btnEnviar = new Button();
            btnBaixar = new Button();
            btnLimpar = new Button();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            tableInferior.SuspendLayout();
            tableRodape.SuspendLayout();
            flowBotoes.SuspendLayout();
            SuspendLayout();
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.Location = new Point(0, 0);
            splitContainer1.Name = "splitContainer1";
            splitContainer1.Orientation = Orientation.Horizontal;
            // 
            // splitContainer1.Panel1
            // 
            splitContainer1.Panel1.Controls.Add(richChat);
            splitContainer1.Panel1.Padding = new Padding(8, 8, 8, 4);
            splitContainer1.Panel1MinSize = 200;
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.Controls.Add(tableInferior);
            splitContainer1.Panel2.Padding = new Padding(8, 4, 8, 8);
            splitContainer1.Panel2MinSize = 170;
            splitContainer1.Size = new Size(944, 641);
            splitContainer1.SplitterDistance = 440;
            splitContainer1.SplitterWidth = 6;
            splitContainer1.TabIndex = 0;
            // 
            // richChat
            // 
            richChat.BackColor = Color.White;
            richChat.BorderStyle = BorderStyle.None;
            richChat.Dock = DockStyle.Fill;
            richChat.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
            richChat.HideSelection = false;
            richChat.Location = new Point(8, 8);
            richChat.Name = "richChat";
            richChat.ReadOnly = true;
            richChat.Size = new Size(928, 428);
            richChat.TabIndex = 0;
            richChat.TabStop = false;
            // 
            // tableInferior
            // 
            tableInferior.ColumnCount = 1;
            tableInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableInferior.Controls.Add(txtEntrada, 0, 0);
            tableInferior.Controls.Add(progressBar, 0, 1);
            tableInferior.Controls.Add(tableRodape, 0, 2);
            tableInferior.Dock = DockStyle.Fill;
            tableInferior.Location = new Point(8, 4);
            tableInferior.Margin = new Padding(0);
            tableInferior.Name = "tableInferior";
            tableInferior.RowCount = 3;
            tableInferior.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableInferior.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            tableInferior.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            tableInferior.Size = new Size(928, 185);
            tableInferior.TabIndex = 0;
            // 
            // txtEntrada
            // 
            txtEntrada.AcceptsReturn = true;
            txtEntrada.Dock = DockStyle.Fill;
            txtEntrada.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
            txtEntrada.Location = new Point(3, 3);
            txtEntrada.Multiline = true;
            txtEntrada.Name = "txtEntrada";
            txtEntrada.ScrollBars = ScrollBars.Vertical;
            txtEntrada.Size = new Size(922, 119);
            txtEntrada.TabIndex = 0;
            txtEntrada.KeyDown += txtEntrada_KeyDown;
            // 
            // progressBar
            // 
            progressBar.Dock = DockStyle.Fill;
            progressBar.Location = new Point(4, 127);
            progressBar.Margin = new Padding(4, 2, 4, 2);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(920, 16);
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.TabIndex = 1;
            progressBar.Visible = false;
            // 
            // tableRodape
            // 
            tableRodape.ColumnCount = 2;
            tableRodape.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableRodape.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tableRodape.Controls.Add(lblStatus, 0, 0);
            tableRodape.Controls.Add(flowBotoes, 1, 0);
            tableRodape.Dock = DockStyle.Fill;
            tableRodape.Location = new Point(0, 141);
            tableRodape.Margin = new Padding(0);
            tableRodape.Name = "tableRodape";
            tableRodape.RowCount = 1;
            tableRodape.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableRodape.Size = new Size(928, 44);
            tableRodape.TabIndex = 2;
            // 
            // lblStatus
            // 
            lblStatus.AutoEllipsis = true;
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.ForeColor = Color.DimGray;
            lblStatus.Location = new Point(4, 0);
            lblStatus.Margin = new Padding(4, 0, 4, 0);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(480, 44);
            lblStatus.TabIndex = 0;
            lblStatus.Text = "Iniciando...";
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // flowBotoes
            // 
            flowBotoes.AutoSize = true;
            flowBotoes.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flowBotoes.Controls.Add(btnEnviar);
            flowBotoes.Controls.Add(btnBaixar);
            flowBotoes.Controls.Add(btnLimpar);
            flowBotoes.Dock = DockStyle.Fill;
            flowBotoes.FlowDirection = FlowDirection.RightToLeft;
            flowBotoes.Location = new Point(491, 0);
            flowBotoes.Margin = new Padding(0);
            flowBotoes.Name = "flowBotoes";
            flowBotoes.Size = new Size(437, 44);
            flowBotoes.TabIndex = 1;
            flowBotoes.WrapContents = false;
            // 
            // btnEnviar
            // 
            btnEnviar.BackColor = Color.FromArgb(0, 90, 200);
            btnEnviar.FlatAppearance.BorderSize = 0;
            btnEnviar.FlatStyle = FlatStyle.Flat;
            btnEnviar.ForeColor = Color.White;
            btnEnviar.Location = new Point(343, 4);
            btnEnviar.Margin = new Padding(4);
            btnEnviar.Name = "btnEnviar";
            btnEnviar.Size = new Size(90, 34);
            btnEnviar.TabIndex = 0;
            btnEnviar.Text = "Enviar";
            btnEnviar.UseVisualStyleBackColor = false;
            btnEnviar.Click += btnEnviar_Click;
            // 
            // btnBaixar
            // 
            btnBaixar.Location = new Point(205, 4);
            btnBaixar.Margin = new Padding(4);
            btnBaixar.Name = "btnBaixar";
            btnBaixar.Size = new Size(130, 34);
            btnBaixar.TabIndex = 1;
            btnBaixar.Text = "Baixar Modelos";
            btnBaixar.UseVisualStyleBackColor = true;
            btnBaixar.Click += btnBaixar_Click;
            // 
            // btnLimpar
            // 
            btnLimpar.Location = new Point(57, 4);
            btnLimpar.Margin = new Padding(4);
            btnLimpar.Name = "btnLimpar";
            btnLimpar.Size = new Size(140, 34);
            btnLimpar.TabIndex = 2;
            btnLimpar.Text = "Limpar Conversa";
            btnLimpar.UseVisualStyleBackColor = true;
            btnLimpar.Click += btnLimpar_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(944, 641);
            Controls.Add(splitContainer1);
            MinimumSize = new Size(800, 600);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "AgenteTucano";
            FormClosing += MainForm_FormClosing;
            Load += MainForm_Load;
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel2.ResumeLayout(false);
            splitContainer1.ResumeLayout(false);
            tableInferior.ResumeLayout(false);
            tableRodape.ResumeLayout(false);
            tableRodape.PerformLayout();
            flowBotoes.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private SplitContainer splitContainer1;
        private RichTextBox richChat;
        private TableLayoutPanel tableInferior;
        private TextBox txtEntrada;
        private ProgressBar progressBar;
        private TableLayoutPanel tableRodape;
        private Label lblStatus;
        private FlowLayoutPanel flowBotoes;
        private Button btnEnviar;
        private Button btnBaixar;
        private Button btnLimpar;
    }
}
