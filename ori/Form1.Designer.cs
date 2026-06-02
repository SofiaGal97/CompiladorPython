namespace Compilador
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblTitulo     = new System.Windows.Forms.Label();
            pnlEditor     = new System.Windows.Forms.Panel();
            rtbLineas     = new System.Windows.Forms.RichTextBox();
            rtbCodigo     = new System.Windows.Forms.RichTextBox();
            pnlBoton      = new System.Windows.Forms.Panel();
            btnAnalizar   = new System.Windows.Forms.Button();
            lblResultado  = new System.Windows.Forms.Label();
            tabControl    = new System.Windows.Forms.TabControl();
            tabLexico     = new System.Windows.Forms.TabPage();
            tabSintactico = new System.Windows.Forms.TabPage();
            tabSemantico  = new System.Windows.Forms.TabPage();
            tabSimbolos   = new System.Windows.Forms.TabPage();
            tabErrores    = new System.Windows.Forms.TabPage();
            dgvTokens     = new System.Windows.Forms.DataGridView();
            dgvSintactico = new System.Windows.Forms.DataGridView();
            dgvSemantico  = new System.Windows.Forms.DataGridView();
            dgvSimbolos   = new System.Windows.Forms.DataGridView();
            dgvErrores    = new System.Windows.Forms.DataGridView();

            // ── lblTitulo ─────────────────────────────────────────────────
            lblTitulo.Dock      = System.Windows.Forms.DockStyle.Top;
            lblTitulo.Height    = 36;
            lblTitulo.Text      = "  Compilador Python — Ingresa tu código:";
            lblTitulo.Font      = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            lblTitulo.BackColor = System.Drawing.Color.FromArgb(46, 70, 146);
            lblTitulo.ForeColor = System.Drawing.Color.White;
            lblTitulo.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            // ── rtbLineas — gutter de números ─────────────────────────────
            // ScrollBars.None es CRÍTICO: no debe tener scroll propio.
            // Lo moveremos manualmente con EM_LINESCROLL (Win32).
            rtbLineas.Dock        = System.Windows.Forms.DockStyle.Left;
            rtbLineas.Width       = 52;
            rtbLineas.Font        = new System.Drawing.Font("Courier New", 10F);
            rtbLineas.BackColor   = System.Drawing.Color.FromArgb(225, 225, 225);
            rtbLineas.ForeColor   = System.Drawing.Color.FromArgb(80, 80, 80);
            rtbLineas.ScrollBars  = System.Windows.Forms.RichTextBoxScrollBars.None;
            rtbLineas.BorderStyle = System.Windows.Forms.BorderStyle.None;
            rtbLineas.ReadOnly    = true;
            rtbLineas.TabStop     = false;
            rtbLineas.WordWrap    = false;
            rtbLineas.Text        = "   1";

            // ── rtbCodigo — editor principal ──────────────────────────────
            rtbCodigo.Dock        = System.Windows.Forms.DockStyle.Fill;
            rtbCodigo.Font        = new System.Drawing.Font("Courier New", 10F);
            rtbCodigo.ScrollBars  = System.Windows.Forms.RichTextBoxScrollBars.Both;
            rtbCodigo.AcceptsTab  = true;
            rtbCodigo.WordWrap    = false;
            rtbCodigo.BorderStyle = System.Windows.Forms.BorderStyle.None;
            rtbCodigo.BackColor   = System.Drawing.Color.FromArgb(30, 30, 30);
            rtbCodigo.ForeColor   = System.Drawing.Color.FromArgb(220, 220, 220);
            rtbCodigo.TextChanged += new System.EventHandler(this.rtbCodigo_TextChanged);
            rtbCodigo.VScroll     += new System.EventHandler(this.rtbCodigo_VScroll);
            rtbCodigo.KeyUp       += new System.Windows.Forms.KeyEventHandler(this.rtbCodigo_KeyUp);
            rtbCodigo.MouseUp     += new System.Windows.Forms.MouseEventHandler(this.rtbCodigo_MouseUp);

            // ── pnlEditor ─────────────────────────────────────────────────
            pnlEditor.Dock        = System.Windows.Forms.DockStyle.Top;
            pnlEditor.Height      = 230;
            pnlEditor.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            pnlEditor.Controls.Add(rtbCodigo);
            pnlEditor.Controls.Add(rtbLineas);

            // ── pnlBoton ──────────────────────────────────────────────────
            pnlBoton.Dock      = System.Windows.Forms.DockStyle.Top;
            pnlBoton.Height    = 52;
            pnlBoton.BackColor = System.Drawing.Color.FromArgb(245, 245, 245);

            btnAnalizar.Text      = "▶   Analizar / Compilar";
            btnAnalizar.Font      = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            btnAnalizar.BackColor = System.Drawing.Color.FromArgb(46, 70, 146);
            btnAnalizar.ForeColor = System.Drawing.Color.White;
            btnAnalizar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnAnalizar.Size      = new System.Drawing.Size(260, 36);
            btnAnalizar.Top       = 8;
            btnAnalizar.Anchor    = System.Windows.Forms.AnchorStyles.None;
            btnAnalizar.Click    += new System.EventHandler(this.btnAnalizar_Click);
            pnlBoton.Controls.Add(btnAnalizar);
            pnlBoton.Resize += (s, e) => btnAnalizar.Left = (pnlBoton.Width - btnAnalizar.Width) / 2;

            // ── lblResultado ──────────────────────────────────────────────
            lblResultado.Dock      = System.Windows.Forms.DockStyle.Top;
            lblResultado.AutoSize  = false;
            lblResultado.Height    = 30;
            lblResultado.Text      = "  Esperando código...";
            lblResultado.Font      = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            lblResultado.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            lblResultado.BackColor = System.Drawing.Color.FromArgb(245, 245, 245);

            // ── DataGridViews ─────────────────────────────────────────────
            dgvTokens.Dock     = System.Windows.Forms.DockStyle.Fill;
            dgvSintactico.Dock = System.Windows.Forms.DockStyle.Fill;
            dgvSemantico.Dock  = System.Windows.Forms.DockStyle.Fill;
            dgvSimbolos.Dock   = System.Windows.Forms.DockStyle.Fill;
            dgvErrores.Dock    = System.Windows.Forms.DockStyle.Fill;

            // ── Pestañas ──────────────────────────────────────────────────
            tabLexico.Text     = "📝 1. Léxico";
            tabSintactico.Text = "🌳 2. Sintáctico";
            tabSemantico.Text  = "🔍 3. Semántico";
            tabSimbolos.Text   = "📋 4. Símbolos";
            tabErrores.Text    = "❌ 5. Errores";

            tabLexico.Controls.Add(dgvTokens);
            tabSintactico.Controls.Add(dgvSintactico);
            tabSemantico.Controls.Add(dgvSemantico);
            tabSimbolos.Controls.Add(dgvSimbolos);
            tabErrores.Controls.Add(dgvErrores);

            tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            tabControl.Controls.Add(tabLexico);
            tabControl.Controls.Add(tabSintactico);
            tabControl.Controls.Add(tabSemantico);
            tabControl.Controls.Add(tabSimbolos);
            tabControl.Controls.Add(tabErrores);

            Controls.Add(tabControl);
            Controls.Add(lblResultado);
            Controls.Add(pnlBoton);
            Controls.Add(pnlEditor);
            Controls.Add(lblTitulo);

            Text          = "Compilador Python — Ingeniería en Sistemas";
            Size          = new System.Drawing.Size(1100, 740);
            MinimumSize   = new System.Drawing.Size(800, 550);
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            BackColor     = System.Drawing.Color.White;
        }

        private System.Windows.Forms.Label        lblTitulo;
        private System.Windows.Forms.Panel        pnlEditor;
        private System.Windows.Forms.RichTextBox  rtbLineas;
        private System.Windows.Forms.RichTextBox  rtbCodigo;
        private System.Windows.Forms.Panel        pnlBoton;
        private System.Windows.Forms.Button       btnAnalizar;
        private System.Windows.Forms.Label        lblResultado;
        private System.Windows.Forms.TabControl   tabControl;
        private System.Windows.Forms.TabPage      tabLexico, tabSintactico, tabSemantico, tabSimbolos, tabErrores;
        private System.Windows.Forms.DataGridView dgvTokens, dgvSintactico, dgvSemantico, dgvSimbolos, dgvErrores;
    }
}
