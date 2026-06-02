using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Compilador
{
    public partial class Form1 : Form
    {
        // ════════════════════════════════════════════════════════════════════
        //  WIN32 — La solución REAL al scroll sincronizado
        //
        //  EM_GETFIRSTVISIBLELINE : le pregunta al RichTextBox cuál es
        //                           la primera línea visible actualmente.
        //  EM_LINESCROLL          : le ordena al RichTextBox moverse
        //                           exactamente N líneas hacia abajo.
        //
        //  Con estos dos mensajes nativos de Windows la sincronización
        //  es perfecta porque trabajamos en LÍNEAS, no en píxeles.
        // ════════════════════════════════════════════════════════════════════
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;  // obtener 1ª línea visible
        private const int EM_LINESCROLL          = 0x00B6;  // mover N líneas


        // ════════════════════════════════════════════════════════════════════
        //  PALABRAS RESERVADAS DE PYTHON
        // ════════════════════════════════════════════════════════════════════
        static readonly HashSet<string> Reservadas = new HashSet<string>
        {
            "False","None","True","and","as","assert","async","await",
            "break","class","continue","def","del","elif","else","except",
            "finally","for","from","global","if","import","in","is",
            "lambda","nonlocal","not","or","pass","raise","return","try",
            "while","with","yield",
            "print","input","int","float","str","bool","list","dict",
            "tuple","set","len","range","type","abs","max","min",
            "sum","sorted","reversed","enumerate","zip","map","filter",
            "open","super","isinstance","issubclass","hasattr","getattr",
            "setattr","delattr","staticmethod","classmethod","property",
            "repr","round","pow","divmod","hex","oct","bin","ord","chr",
            "id","hash","callable","vars","dir","help","eval","exec",
            "compile","globals","locals","__import__","object","format",
            "Exception","BaseException","ValueError","TypeError","NameError",
            "IndexError","KeyError","AttributeError","ImportError","OSError",
            "IOError","FileNotFoundError","ZeroDivisionError","OverflowError",
            "RuntimeError","StopIteration","GeneratorExit","SystemExit",
            "KeyboardInterrupt","NotImplementedError","RecursionError",
            "MemoryError","ArithmeticError","LookupError","EnvironmentError",
            "ConnectionError","TimeoutError","PermissionError","UnicodeError",
            "AssertionError","EOFError","SyntaxError","IndentationError",
            "TabError","SystemError","Warning","UserWarning"
        };

        List<Token>    tokens  = new List<Token>();
        List<string[]> sint    = new List<string[]>();
        List<string[]> sem     = new List<string[]>();
        List<string[]> simb    = new List<string[]>();
        List<string[]> errores = new List<string[]>();

        public Form1()
        {
            InitializeComponent();
            ConfigurarTablas();
            ActualizarNumeros();
        }

        // ════════════════════════════════════════════════════════════════════
        //  EVENTOS DEL EDITOR
        // ════════════════════════════════════════════════════════════════════
        private void rtbCodigo_TextChanged(object sender, EventArgs e) => ActualizarNumeros();
        private void rtbCodigo_VScroll(object sender, EventArgs e)     => SincronizarScroll();
        private void rtbCodigo_KeyUp(object sender, KeyEventArgs e)    => SincronizarScroll();
        private void rtbCodigo_MouseUp(object sender, MouseEventArgs e)=> SincronizarScroll();

        // ── Regenera los números 1,2,3... según cuántas líneas hay ────────
        void ActualizarNumeros()
        {
            int total = rtbCodigo.Lines.Length;
            if (total < 1) total = 1;

            var sb = new StringBuilder();
            for (int n = 1; n <= total; n++)
                sb.AppendLine(("" + n).PadLeft(4));   // alineado a la derecha

            // Actualizar texto sin mover el caret
            rtbLineas.SuspendLayout();
            int selInicio = rtbLineas.SelectionStart;
            rtbLineas.Text = sb.ToString().TrimEnd('\r', '\n');
            rtbLineas.SelectionStart  = 0;
            rtbLineas.SelectionLength = 0;
            rtbLineas.ResumeLayout();

            // Sincronizar con la posición actual del editor
            SincronizarScroll();
        }

        // ── La clave: leer línea visible del editor con EM_GETFIRSTVISIBLELINE
        //    y mover rtbLineas la diferencia con EM_LINESCROLL ───────────────
        void SincronizarScroll()
        {
            // 1. Preguntar a Windows cuál es la PRIMERA línea visible en rtbCodigo
            int lineaCodigo = (int)SendMessage(
                rtbCodigo.Handle,
                EM_GETFIRSTVISIBLELINE,
                IntPtr.Zero, IntPtr.Zero);

            // 2. Preguntar lo mismo para rtbLineas
            int lineaLineas = (int)SendMessage(
                rtbLineas.Handle,
                EM_GETFIRSTVISIBLELINE,
                IntPtr.Zero, IntPtr.Zero);

            // 3. Calcular cuántas líneas hay que mover rtbLineas
            int delta = lineaCodigo - lineaLineas;

            // 4. Si hay diferencia, mover rtbLineas ese delta
            //    EM_LINESCROLL: wParam=scroll horizontal (0), lParam=líneas verticales
            if (delta != 0)
            {
                SendMessage(
                    rtbLineas.Handle,
                    EM_LINESCROLL,
                    IntPtr.Zero,
                    (IntPtr)delta);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        //  TABLAS
        // ════════════════════════════════════════════════════════════════════
        void ConfigurarTablas()
        {
            CrearTabla(dgvTokens,    "Tipo Token",   "Lexema",   "Línea", "Columna", "Índice");
            CrearTabla(dgvSintactico,"Regla",        "Detalle",  "Línea", "Estado");
            CrearTabla(dgvSemantico, "Verificación", "Detalle",  "Línea", "Estado");
            CrearTabla(dgvSimbolos,  "Nombre",       "Tipo",     "Valor", "Línea",  "Ámbito");
            CrearTabla(dgvErrores,   "Fase",         "Línea",    "¿Qué pasó?","¿Por qué?","¿Cómo corregirlo?");
            dgvErrores.ColumnHeadersDefaultCellStyle.BackColor = Color.DarkRed;
            dgvErrores.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvErrores.EnableHeadersVisualStyles = false;
        }

        void CrearTabla(DataGridView dgv, params string[] cols)
        {
            dgv.Columns.Clear();
            foreach (string c in cols) dgv.Columns.Add(c, c);
            dgv.ReadOnly            = true;
            dgv.AllowUserToAddRows  = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.RowHeadersVisible   = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(46, 70, 146);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.EnableHeadersVisualStyles = false;
        }

        // ════════════════════════════════════════════════════════════════════
        //  BOTÓN COMPILAR
        // ════════════════════════════════════════════════════════════════════
        private void btnAnalizar_Click(object sender, EventArgs e)
        {
            tokens.Clear(); sint.Clear(); sem.Clear(); simb.Clear(); errores.Clear();
            dgvTokens.Rows.Clear(); dgvSintactico.Rows.Clear();
            dgvSemantico.Rows.Clear(); dgvSimbolos.Rows.Clear(); dgvErrores.Rows.Clear();

            string codigo = rtbCodigo.Text;
            if (string.IsNullOrWhiteSpace(codigo))
            {
                MessageBox.Show("Escribe código Python primero.", "Sin código",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            FaseLexico(codigo);
            FaseSimbolos();
            FaseSintactico();
            FaseSemantico();

            foreach (Token t in tokens)
            {
                int idx = dgvTokens.Rows.Add(t.Tipo, t.Lexema, t.Linea, t.Columna, t.Indice);
                dgvTokens.Rows[idx].Cells[0].Style.ForeColor = ColorToken(t.Tipo);
                dgvTokens.Rows[idx].Cells[0].Style.Font = new Font(dgvTokens.Font, FontStyle.Bold);
            }
            foreach (string[] f in sint)   FilaColor(dgvSintactico, f, 3);
            foreach (string[] f in sem)    FilaColor(dgvSemantico,  f, 3);
            foreach (string[] f in simb)
            {
                int idx = dgvSimbolos.Rows.Add(f);
                if (idx == 0) dgvSimbolos.Rows[0].DefaultCellStyle.BackColor = Color.FromArgb(46,70,146);
            }
            foreach (string[] f in errores)
            {
                int idx = dgvErrores.Rows.Add(f);
                dgvErrores.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255,200,200);
                dgvErrores.Rows[idx].DefaultCellStyle.ForeColor = Color.DarkRed;
                dgvErrores.Rows[idx].Cells[0].Style.BackColor   = Color.FromArgb(46,70,146);
                dgvErrores.Rows[idx].Cells[0].Style.ForeColor   = Color.White;
            }

            int nErr = errores.Count;
            lblResultado.Text = nErr == 0
                ? "✅  " + tokens.Count + " tokens — Compilación exitosa"
                : "❌  " + nErr + " error(es)  |  " + tokens.Count + " tokens — revisa la pestaña Errores";
            lblResultado.ForeColor = nErr == 0 ? Color.DarkGreen : Color.DarkRed;
            if (nErr > 0) tabControl.SelectedTab = tabErrores;
        }

        // ════════════════════════════════════════════════════════════════════
        //  FASE 1 — LÉXICO
        // ════════════════════════════════════════════════════════════════════
        void FaseLexico(string txt)
        {
            int i = 0, linea = 1, col = 1;
            while (i < txt.Length)
            {
                char c = txt[i];
                if (c == '\n') { linea++; col = 1; i++; continue; }
                if (c == ' ' || c == '\r' || c == '\t') { col++; i++; continue; }

                if (c == '#')
                {
                    int ci=col, ii=i; string lex="";
                    while (i < txt.Length && txt[i] != '\n') { lex += txt[i]; i++; col++; }
                    tokens.Add(new Token("COMENTARIO", lex, linea, ci, ii)); continue;
                }

                if (i+2 < txt.Length &&
                    ((c=='"' && txt[i+1]=='"' && txt[i+2]=='"') ||
                     (c=='\'' && txt[i+1]=='\'' && txt[i+2]=='\'')))
                {
                    char q=c; int ci=col, ii=i; string lex=""+c+c+c;
                    i+=3; col+=3; bool cerrada=false;
                    while (i+2 < txt.Length)
                    {
                        if (txt[i]==q&&txt[i+1]==q&&txt[i+2]==q) { lex+=""+q+q+q; i+=3; col+=3; cerrada=true; break; }
                        if (txt[i]=='\n') { linea++; col=1; }
                        lex+=txt[i]; i++; col++;
                    }
                    if (!cerrada) NuevoError("Léxico",linea,ci,"Cadena triple no cerrada","Falta cierre "+q+q+q,"Agrega "+q+q+q+" al final");
                    tokens.Add(new Token("CADENA", lex, linea, ci, ii)); continue;
                }

                if (c=='"' || c=='\'')
                {
                    char q=c; int ci=col, ii=i; string lex=""+c;
                    i++; col++;
                    while (i < txt.Length && txt[i]!=q && txt[i]!='\n')
                    {
                        if (txt[i]=='\\' && i+1<txt.Length) { lex+=txt[i]; lex+=txt[i+1]; i+=2; col+=2; }
                        else { lex+=txt[i]; i++; col++; }
                    }
                    if (i<txt.Length && txt[i]==q) { lex+=txt[i]; i++; col++; }
                    else NuevoError("Léxico",linea,ci,"Cadena no cerrada","Falta '"+q+"' de cierre","Agrega "+q+" al final");
                    tokens.Add(new Token("CADENA", lex, linea, ci, ii)); continue;
                }

                if (char.IsLetter(c) || c=='_')
                {
                    int ci=col, ii=i; string lex="";
                    while (i<txt.Length && (char.IsLetterOrDigit(txt[i])||txt[i]=='_')) { lex+=txt[i]; i++; col++; }
                    tokens.Add(new Token(Reservadas.Contains(lex)?"RESERVADO":"IDENTIFICADOR", lex, linea, ci, ii));
                    continue;
                }

                if (char.IsDigit(c))
                {
                    int ci=col, ii=i; string lex=""; bool esf=false, err=false; int pts=0;
                    while (i<txt.Length && (char.IsDigit(txt[i])||txt[i]=='.'))
                    { if (txt[i]=='.') { pts++; if (pts>1) err=true; esf=true; } lex+=txt[i]; i++; col++; }
                    if (err) { NuevoError("Léxico",linea,ci,"Número mal formado '"+lex+"'","Más de un punto decimal","Corrígelo: 3.14"); tokens.Add(new Token("ERROR",lex,linea,ci,ii)); }
                    else { if (lex.EndsWith(".")) { esf=false; lex=lex.TrimEnd('.'); i--; col--; } tokens.Add(new Token(esf?"NUMERO_FLOAT":"NUMERO_INT",lex,linea,ci,ii)); }
                    continue;
                }

                if (i+1 < txt.Length)
                {
                    string dos=""+c+txt[i+1];
                    if (dos=="=="||dos=="!="||dos=="<="||dos==">="||dos=="**"||dos=="//"||
                        dos=="+="||dos=="-="||dos=="*="||dos=="/="||dos=="%="||dos=="->"||
                        dos=="::"||dos=="<<"||dos==">>"||dos=="&="||dos=="|="||dos=="^=")
                    { tokens.Add(new Token("OPERADOR",dos,linea,col,i)); i+=2; col+=2; continue; }
                }

                if ("+-*/%=<>!&|^~@".IndexOf(c)>=0) { tokens.Add(new Token("OPERADOR",""+c,linea,col,i)); i++; col++; continue; }
                if ("()[]{}:;,.".IndexOf(c)>=0)     { tokens.Add(new Token("DELIMITADOR",""+c,linea,col,i)); i++; col++; continue; }

                NuevoError("Léxico",linea,col,"Carácter no reconocido '"+c+"'","No pertenece a Python","Elimínalo de la línea "+linea);
                tokens.Add(new Token("ERROR",""+c,linea,col,i)); i++; col++;
            }
        }

        // ════════════════════════════════════════════════════════════════════
        //  FASE 4 — TABLA DE SÍMBOLOS
        // ════════════════════════════════════════════════════════════════════
        void FaseSimbolos()
        {
            string ambito="Global";
            for (int i=0; i<tokens.Count; i++)
            {
                Token t=tokens[i];
                if (Es(t,"RESERVADO","def")&&i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR")
                {
                    string nom=tokens[i+1].Lexema; ambito=nom;
                    if (!ExisteEnSimbolos(nom)) simb.Add(R(nom,"Función","def "+nom+"(...)",""+t.Linea,"Global"));
                    int j=i+2;
                    if (j<tokens.Count&&tokens[j].Lexema=="(") { j++;
                        while (j<tokens.Count&&tokens[j].Lexema!=")")
                        { if (tokens[j].Tipo=="IDENTIFICADOR"&&tokens[j].Lexema!="self"&&!ExisteEnSimbolos(tokens[j].Lexema)) simb.Add(R(tokens[j].Lexema,"Parámetro","param",""+tokens[j].Linea,nom)); j++; } }
                    continue;
                }
                if (t.Tipo=="IDENTIFICADOR"&&Sigue(i,"=")&&!Sigue2(i,"="))
                { string nom=t.Lexema, val=(i+2<tokens.Count)?tokens[i+2].Lexema:"?", tip=(i+2<tokens.Count)?TipoDato(tokens[i+2]):"?";
                  if (!ExisteEnSimbolos(nom)) simb.Add(R(nom,tip,val,""+t.Linea,ambito)); else ActualizarValorSimbolo(nom,val,tip); continue; }
                if (t.Tipo=="IDENTIFICADOR"&&i+1<tokens.Count)
                { string sig=tokens[i+1].Lexema;
                  if (sig=="+="||sig=="-="||sig=="*="||sig=="/="||sig=="%=")
                  { string nom=t.Lexema, val=(i+2<tokens.Count)?sig+tokens[i+2].Lexema:sig+"?";
                    if (!ExisteEnSimbolos(nom)) simb.Add(R(nom,"Variable",val,""+t.Linea,ambito)); else ActualizarValorSimbolo(nom,val,"?"); } }
                if (Es(t,"RESERVADO","for")&&i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR")
                { string v=tokens[i+1].Lexema; if (!ExisteEnSimbolos(v)) simb.Add(R(v,"Iterador","for loop",""+t.Linea,ambito)); continue; }
                if (Es(t,"RESERVADO","import")&&i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR")
                { string m=tokens[i+1].Lexema; if (!ExisteEnSimbolos(m)) simb.Add(R(m,"Módulo","import",""+t.Linea,"Global")); continue; }
                if (Es(t,"RESERVADO","from")&&i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR")
                { string m=tokens[i+1].Lexema; if (!ExisteEnSimbolos(m)) simb.Add(R(m,"Módulo (from)","import parcial",""+t.Linea,"Global")); continue; }
                if (Es(t,"RESERVADO","class")&&i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR")
                { string n=tokens[i+1].Lexema; ambito=n; if (!ExisteEnSimbolos(n)) simb.Add(R(n,"Clase","class "+n,""+t.Linea,"Global")); continue; }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        //  FASE 2 — SINTÁCTICO
        // ════════════════════════════════════════════════════════════════════
        void FaseSintactico()
        {
            VerificarBalance();
            for (int i=0; i<tokens.Count; i++)
            {
                Token t=tokens[i];
                if (Es(t,"RESERVADO","def"))
                { bool tN=i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR", tA=tN&&i+2<tokens.Count&&tokens[i+2].Lexema=="(", tC=HayEnLinea(i,")"), tK=HayEnLinea(i,":");
                  string nom=tN?tokens[i+1].Lexema:"?";
                  if (tN&&tA&&tC&&tK) sint.Add(R("def "+nom+"(...):","Definición función",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("def","Función mal escrita",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Función mal definida",!tN?"Falta nombre":!tA?"Falta '('":!tC?"Falta ')'":"Falta ':'","def nombre(params):"); } }
                if (Es(t,"RESERVADO","if")||Es(t,"RESERVADO","elif")||Es(t,"RESERVADO","while"))
                { bool hC=i+1<tokens.Count&&tokens[i+1].Linea==t.Linea&&tokens[i+1].Lexema!=":";
                  if (HayEnLinea(i,":")&&hC) sint.Add(R(t.Lexema+" condición:","Estructura control",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R(t.Lexema,!hC?"Falta condición":"Falta ':'",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Error en '"+t.Lexema+"'",!hC?"Falta condición":"Falta ':'",t.Lexema+" condición:"); } }
                if (Es(t,"RESERVADO","else")||Es(t,"RESERVADO","try")||Es(t,"RESERVADO","finally"))
                { if (HayEnLinea(i,":")) sint.Add(R(t.Lexema+":","Estructura control",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R(t.Lexema,"Falta ':'",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Falta ':' en '"+t.Lexema+"'","Siempre va con ':'",t.Lexema+":"); } }
                if (Es(t,"RESERVADO","for"))
                { bool tI=HayEnLinea(i,"in"), tK=HayEnLinea(i,":");
                  if (tI&&tK) sint.Add(R("for var in iterable:","Bucle for",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("for","Estructura incorrecta",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Bucle 'for' mal escrito",!tI?"Falta 'in'":"Falta ':'","for variable in iterable:"); } }
                if (Es(t,"RESERVADO","class"))
                { bool tN=i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR", tK=HayEnLinea(i,":");
                  if (tN&&tK) sint.Add(R("class "+(tN?tokens[i+1].Lexema:"?")+":","Definición clase",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("class","Clase mal definida",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Clase mal definida",!tN?"Falta nombre":"Falta ':'","class Nombre:"); } }
                if (Es(t,"RESERVADO","import")||Es(t,"RESERVADO","from"))
                { if (i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR") sint.Add(R(t.Lexema+" ...","Importación",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R(t.Lexema,"Falta módulo",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"'"+t.Lexema+"' sin módulo","Falta módulo","import modulo"); } }
                if (Es(t,"RESERVADO","with"))
                { if (HayEnLinea(i,":")) sint.Add(R("with ...:","Gestor contexto",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("with","Falta ':'",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Falta ':' en 'with'","Siempre termina con ':'","with expr as v:"); } }
                if (Es(t,"RESERVADO","except"))
                { if (HayEnLinea(i,":")) sint.Add(R("except ...:","Captura excepción",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("except","Falta ':'",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Falta ':' en 'except'","Siempre termina con ':'","except Error:"); } }
                if (Es(t,"RESERVADO","lambda"))
                { if (HayEnLinea(i,":")) sint.Add(R("lambda ...:","Función lambda",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("lambda","Falta ':'",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Falta ':' en 'lambda'","Necesita ':'","lambda x: x+1"); } }
                if (Es(t,"RESERVADO","print"))
                { if (i+1<tokens.Count&&tokens[i+1].Lexema=="(") sint.Add(R("print(...)","Llamada print",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("print","Falta paréntesis",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"print sin paréntesis","En Python 3 es función","print(\"msg\")"); } }
                if (t.Tipo=="IDENTIFICADOR"&&Sigue(i,"=")&&!Sigue2(i,"="))
                { bool tv=i+2<tokens.Count&&tokens[i+2].Linea==t.Linea;
                  if (tv) sint.Add(R(t.Lexema+" = valor","Asignación",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R(t.Lexema+" =","Sin valor",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"Asignación incompleta","Falta valor",t.Lexema+" = 0"); } }
                if (Es(t,"RESERVADO","return")) sint.Add(R("return [valor]","Retorno función",""+t.Linea,"✅ Correcto"));
                if (Es(t,"RESERVADO","pass"))   sint.Add(R("pass","Bloque vacío",""+t.Linea,"✅ Correcto"));
                if (Es(t,"RESERVADO","raise"))  sint.Add(R("raise ...","Lanzar excepción",""+t.Linea,"✅ Correcto"));
                if (Es(t,"RESERVADO","yield"))  sint.Add(R("yield [valor]","Generador",""+t.Linea,"✅ Correcto"));
                if (Es(t,"RESERVADO","assert"))
                { if (i+1<tokens.Count&&tokens[i+1].Linea==t.Linea) sint.Add(R("assert expr","Aserción",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("assert","Sin expresión",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"assert sin expresión","Necesita condición","assert cond, 'msg'"); } }
                if (Es(t,"RESERVADO","del"))
                { if (i+1<tokens.Count&&tokens[i+1].Linea==t.Linea) sint.Add(R("del var","Eliminar variable",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R("del","Sin objetivo",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"del sin variable","Falta objetivo","del nombre"); } }
                if (Es(t,"RESERVADO","global")||Es(t,"RESERVADO","nonlocal"))
                { if (i+1<tokens.Count&&tokens[i+1].Tipo=="IDENTIFICADOR") sint.Add(R(t.Lexema+" var","Declaración ámbito",""+t.Linea,"✅ Correcto"));
                  else { sint.Add(R(t.Lexema,"Falta nombre",""+t.Linea,"❌ Error")); NuevoError("Sintáctico",t.Linea,t.Columna,"'"+t.Lexema+"' sin nombre","Falta variable",t.Lexema+" nombre"); } }
            }
        }

        void VerificarBalance()
        {
            var pila = new Stack<Token>();
            var cie  = new Dictionary<char,char>(); cie[')']='{'; cie[']']='['; cie['}']='{';
            cie[')']='(';
            var aper = new HashSet<char>{'(','[','{'};
            foreach (Token t in tokens)
            {
                if (t.Tipo!="DELIMITADOR"||t.Lexema.Length!=1) continue;
                char ch=t.Lexema[0];
                if (aper.Contains(ch)) pila.Push(t);
                else if (cie.ContainsKey(ch))
                { if (pila.Count==0) NuevoError("Sintáctico",t.Linea,t.Columna,"'"+ch+"' sin apertura","No hay '"+cie[ch]+"' previo","Elimina '"+ch+"' o agrega '"+cie[ch]+"'");
                  else { Token top=pila.Pop(); if (top.Lexema[0]!=cie[ch]) NuevoError("Sintáctico",t.Linea,t.Columna,"'"+ch+"' no coincide con '"+top.Lexema+"'","Abierto en línea "+top.Linea,"Usa el cierre correcto"); } }
            }
            while (pila.Count>0)
            { Token t=pila.Pop(); string cr=t.Lexema[0]=='('?")":(t.Lexema[0]=='['?"]":"}"); NuevoError("Sintáctico",t.Linea,t.Columna,"'"+t.Lexema+"' sin cerrar","Abierto sin cierre","Agrega '"+cr+"'"); }
        }

        // ════════════════════════════════════════════════════════════════════
        //  FASE 3 — SEMÁNTICO
        // ════════════════════════════════════════════════════════════════════
        void FaseSemantico()
        {
            for (int i=0; i<tokens.Count; i++)
            {
                Token t=tokens[i];
                if (t.Tipo=="IDENTIFICADOR")
                {
                    bool decl=Sigue(i,"=")&&!Sigue2(i,"="), esPar=i>0&&tokens[i-1].Lexema=="(",
                         esSep=i>0&&tokens[i-1].Lexema==",", esDefN=i>0&&Es(tokens[i-1],"RESERVADO","def"),
                         esClN=i>0&&Es(tokens[i-1],"RESERVADO","class"), esLlam=i+1<tokens.Count&&tokens[i+1].Lexema=="(",
                         esMiem=i>0&&tokens[i-1].Lexema==".", esDot=i+1<tokens.Count&&tokens[i+1].Lexema==".",
                         esImp=i>0&&(Es(tokens[i-1],"RESERVADO","import")||Es(tokens[i-1],"RESERVADO","from")),
                         esFor=i>0&&Es(tokens[i-1],"RESERVADO","for"), esAs=i>0&&Es(tokens[i-1],"RESERVADO","as"),
                         esBlt=Reservadas.Contains(t.Lexema), esIn=i>0&&Es(tokens[i-1],"RESERVADO","in"),
                         esGlb=i>0&&Es(tokens[i-1],"RESERVADO","global"), esNloc=i>0&&Es(tokens[i-1],"RESERVADO","nonlocal"),
                         esDel=i>0&&Es(tokens[i-1],"RESERVADO","del"),
                         esAug=i+1<tokens.Count&&(tokens[i+1].Lexema=="+="||tokens[i+1].Lexema=="-="||tokens[i+1].Lexema=="*="||tokens[i+1].Lexema=="/="||tokens[i+1].Lexema=="%=");
                    bool soloUso=!decl&&!esPar&&!esSep&&!esDefN&&!esClN&&!esLlam&&!esMiem&&!esImp&&!esFor&&!esAs&&!esBlt&&!esDot&&!esIn&&!esGlb&&!esNloc&&!esDel;
                    if (soloUso||esAug)
                    { if (ExisteEnSimbolos(t.Lexema)) sem.Add(R("Variable declarada",t.Lexema,""+t.Linea,"✅ OK"));
                      else { sem.Add(R("Variable no declarada",t.Lexema,""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"Variable '"+t.Lexema+"' no declarada","Se usa sin declararse",t.Lexema+" = valor"); } }
                }
                if (Es(t,"OPERADOR","+")&&i>0&&i+1<tokens.Count)
                { string tI=ObtenerTipoReal(tokens[i-1]), tD=ObtenerTipoReal(tokens[i+1]);
                  bool iN=tI=="Entero"||tI=="Flotante", dN=tD=="Entero"||tD=="Flotante", iC=tI=="Cadena", dC=tD=="Cadena";
                  if ((iN&&dC)||(iC&&dN)) { sem.Add(R("Tipos incompatibles (+)",tokens[i-1].Lexema+"+"+tokens[i+1].Lexema,""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"No se puede sumar número con cadena","Tipos incompatibles","str("+tokens[i-1].Lexema+")+"+tokens[i+1].Lexema); }
                  else if (tI!="?"&&tD!="?") sem.Add(R("Operación válida (+)",tokens[i-1].Lexema+"+"+tokens[i+1].Lexema,""+t.Linea,"✅ OK")); }
                if ((Es(t,"OPERADOR","/")||Es(t,"OPERADOR","//"))&&i+1<tokens.Count&&tokens[i+1].Lexema=="0")
                { sem.Add(R("División por cero",t.Lexema+" 0",""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"División por cero","No se divide entre 0","if divisor != 0"); }
                if (Es(t,"RESERVADO","return")&&!ExisteTipo("Función"))
                { sem.Add(R("return fuera de función","return",""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"return fuera de función","Solo en 'def'","Ponlo dentro de def"); }
                if (Es(t,"RESERVADO","yield")&&!ExisteTipo("Función"))
                { sem.Add(R("yield fuera de función","yield",""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"yield fuera de función","Solo en 'def'","Ponlo dentro de def"); }
                if ((Es(t,"RESERVADO","break")||Es(t,"RESERVADO","continue"))&&!HayReservadaAntes(i,"for")&&!HayReservadaAntes(i,"while"))
                { sem.Add(R(t.Lexema+" fuera de bucle",t.Lexema,""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"'"+t.Lexema+"' fuera de bucle","Solo en for/while","Ponlo dentro de un bucle"); }
                if (t.Tipo=="IDENTIFICADOR"&&i+1<tokens.Count&&tokens[i+1].Lexema=="(")
                { bool blt=Reservadas.Contains(t.Lexema), def=ExisteNombreConTipo(t.Lexema,"Función"), miem=i>0&&tokens[i-1].Lexema==".";
                  if (!blt&&!def&&!miem) { sem.Add(R("Función no definida",t.Lexema+"()",""+t.Linea,"❌ Error")); NuevoError("Semántico",t.Linea,t.Columna,"Función '"+t.Lexema+"' no definida","No declarada con 'def'","def "+t.Lexema+"():"); }
                  else if (def||blt) sem.Add(R("Función válida",t.Lexema+"()",""+t.Linea,"✅ OK")); }
                if (t.Tipo=="IDENTIFICADOR"&&Sigue(i,"=")&&!Sigue2(i,"=")&&i+2<tokens.Count)
                { string tipVal=TipoDato(tokens[i+2]);
                  foreach (string[] s in simb) if (s[0]==t.Lexema&&s[1]!=tipVal&&s[1]!="Variable"&&tipVal!="Variable"&&tipVal!="?")
                  { sem.Add(R("Cambio de tipo",t.Lexema+" era "+s[1]+" ahora "+tipVal,""+t.Linea,"⚠️ Advertencia")); break; } }
            }
        }


        // ════════════════════════════════════════════════════════════════════
        //  UTILIDADES
        // ════════════════════════════════════════════════════════════════════
        string[] R(params string[] c)=>c;
        bool Es(Token t,string tp,string lx)=>t.Tipo==tp&&t.Lexema==lx;
        bool Sigue(int i,string lx)=>i+1<tokens.Count&&tokens[i+1].Lexema==lx;
        bool Sigue2(int i,string lx)=>i+2<tokens.Count&&tokens[i+2].Lexema==lx;
        bool HayEnLinea(int d,string lx){int l=tokens[d].Linea;for(int j=d+1;j<tokens.Count&&tokens[j].Linea==l;j++)if(tokens[j].Lexema==lx)return true;return false;}
        bool HayReservadaAntes(int h,string lx){for(int j=0;j<h;j++)if(Es(tokens[j],"RESERVADO",lx))return true;return false;}
        bool ExisteEnSimbolos(string n){foreach(string[] s in simb)if(s[0]==n)return true;return false;}
        bool ExisteTipo(string t){foreach(string[] s in simb)if(s[1]==t)return true;return false;}
        bool ExisteNombreConTipo(string n,string t){foreach(string[] s in simb)if(s[0]==n&&s[1]==t)return true;return false;}
        void ActualizarValorSimbolo(string n,string v,string t){for(int k=0;k<simb.Count;k++)if(simb[k][0]==n){simb[k][2]=v;if(t!="?")simb[k][1]=t;break;}}
        string TipoDato(Token t){if(t.Tipo=="NUMERO_INT")return"Entero";if(t.Tipo=="NUMERO_FLOAT")return"Flotante";if(t.Tipo=="CADENA")return"Cadena";if(t.Lexema=="True"||t.Lexema=="False")return"Booleano";if(t.Lexema=="None")return"NoneType";return"Variable";}
        string ObtenerTipoReal(Token t){if(t.Tipo=="NUMERO_INT")return"Entero";if(t.Tipo=="NUMERO_FLOAT")return"Flotante";if(t.Tipo=="CADENA")return"Cadena";if(t.Lexema=="True"||t.Lexema=="False")return"Booleano";if(t.Lexema=="None")return"NoneType";if(t.Tipo=="IDENTIFICADOR"){foreach(string[] s in simb)if(s[0]==t.Lexema)return s[1];}return"?";}
        void FilaColor(DataGridView dg,string[] f,int c){int i=dg.Rows.Add(f);bool e=c<f.Length&&f[c].Contains("❌"),a=c<f.Length&&f[c].Contains("⚠️");dg.Rows[i].DefaultCellStyle.BackColor=e?Color.FromArgb(255,220,220):a?Color.FromArgb(255,255,200):Color.FromArgb(220,255,220);if(i==0)dg.Rows[0].Cells[0].Style.BackColor=Color.FromArgb(46,70,146);}
        void NuevoError(string f,int l,int c,string q,string p,string co){errores.Add(R(f,""+l,q,p,co));}
        Color ColorToken(string t){switch(t){case"RESERVADO":return Color.FromArgb(0,0,200);case"IDENTIFICADOR":return Color.Black;case"CADENA":return Color.FromArgb(163,21,21);case"NUMERO_INT":case"NUMERO_FLOAT":return Color.FromArgb(9,134,88);case"OPERADOR":return Color.FromArgb(121,94,38);case"DELIMITADOR":return Color.FromArgb(100,100,100);case"COMENTARIO":return Color.FromArgb(0,128,0);case"ERROR":return Color.Red;default:return Color.Black;}}
    }

    class Token
    {
        public string Tipo,Lexema;
        public int Linea,Columna,Indice;
        public Token(string t,string l,int li,int co,int i){Tipo=t;Lexema=l;Linea=li;Columna=co;Indice=i;}
    }
}
