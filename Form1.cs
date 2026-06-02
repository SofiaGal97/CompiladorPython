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
        //  WIN32 — scroll sincronizado entre editor y numeración de líneas
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        private const int EM_LINESCROLL          = 0x00B6;

        //  PALABRAS RESERVADAS DE PYTHON (keywords + builtins + excepciones)
        static readonly HashSet<string> Reservadas = new HashSet<string>
        {
            // Keywords del lenguaje
            "False","None","True","and","as","assert","async","await",
            "break","class","continue","def","del","elif","else","except",
            "finally","for","from","global","if","import","in","is",
            "lambda","nonlocal","not","or","pass","raise","return","try",
            "while","with","yield",

            // Funciones builtin
            "print","input","int","float","str","bool","list","dict",
            "tuple","set","frozenset","len","range","type","abs","max","min",
            "sum","sorted","reversed","enumerate","zip","map","filter",
            "open","super","isinstance","issubclass","hasattr","getattr",
            "setattr","delattr","staticmethod","classmethod","property",
            "repr","round","pow","divmod","hex","oct","bin","ord","chr",
            "id","hash","callable","vars","dir","help","eval","exec",
            "compile","globals","locals","__import__","object","format",
            "any","all","next","iter","slice","complex","bytes","bytearray",
            "memoryview","__name__","__file__","__doc__","__package__",
            "NotImplemented","Ellipsis","__debug__",

            // Excepciones
            "Exception","BaseException","ValueError","TypeError","NameError",
            "IndexError","KeyError","AttributeError","ImportError","OSError",
            "IOError","FileNotFoundError","ZeroDivisionError","OverflowError",
            "RuntimeError","StopIteration","GeneratorExit","SystemExit",
            "KeyboardInterrupt","NotImplementedError","RecursionError",
            "MemoryError","ArithmeticError","LookupError","EnvironmentError",
            "ConnectionError","TimeoutError","PermissionError","UnicodeError",
            "AssertionError","EOFError","SyntaxError","IndentationError",
            "TabError","SystemError","Warning","UserWarning","DeprecationWarning",
            "UnicodeDecodeError","UnicodeEncodeError","FileExistsError",
            "IsADirectoryError","NotADirectoryError","InterruptedError",
            "BlockingIOError","ChildProcessError","BrokenPipeError",
            "ConnectionAbortedError","ConnectionRefusedError","ConnectionResetError",
            "FloatingPointError","BufferError","StopAsyncIteration",
            "ModuleNotFoundError","UnboundLocalError","ReferenceError"
        };

        //  OPERADORES DE ASIGNACIÓN AUMENTADA
        static readonly HashSet<string> OpsAugmentadas = new HashSet<string>
        { "+=","-=","*=","/=","%=","**=","//=","&=","|=","^=","<<=",">>=" };

        //  LISTAS DE RESULTADOS POR FASE
        List<Token>    tokens  = new List<Token>();
        List<string[]> sint    = new List<string[]>();
        List<string[]> sem     = new List<string[]>();
        List<string[]> simb    = new List<string[]>();
        List<string[]> errores = new List<string[]>();

        //  CONSTRUCTOR
        public Form1()
        {
            InitializeComponent();
            ConfigurarTablas();
            ActualizarNumeros();
        }

        //  EVENTOS DEL EDITOR
        private void rtbCodigo_TextChanged(object sender, EventArgs e) => ActualizarNumeros();
        private void rtbCodigo_VScroll(object sender, EventArgs e)     => SincronizarScroll();
        private void rtbCodigo_KeyUp(object sender, KeyEventArgs e)    => SincronizarScroll();
        private void rtbCodigo_MouseUp(object sender, MouseEventArgs e)=> SincronizarScroll();

        void ActualizarNumeros()
        {
            int total = rtbCodigo.Lines.Length;
            if (total < 1) total = 1;
            var sb = new StringBuilder();
            for (int n = 1; n <= total; n++)
                sb.AppendLine(("" + n).PadLeft(4));
            rtbLineas.SuspendLayout();
            rtbLineas.Text = sb.ToString().TrimEnd('\r', '\n');
            rtbLineas.SelectionStart  = 0;
            rtbLineas.SelectionLength = 0;
            rtbLineas.ResumeLayout();
            SincronizarScroll();
        }

        void SincronizarScroll()
        {
            int lc = (int)SendMessage(rtbCodigo.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
            int ll = (int)SendMessage(rtbLineas.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
            int d  = lc - ll;
            if (d != 0) SendMessage(rtbLineas.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)d);
        }

        //  CONFIGURACIÓN DE TABLAS VISUALES
        void ConfigurarTablas()
        {
            CrearTabla(dgvTokens,    "Tipo Token",    "Lexema",    "Línea", "Columna", "Índice");
            CrearTabla(dgvSintactico,"Construcción",  "Detalle",   "Línea", "Estado");
            CrearTabla(dgvSemantico, "Verificación",  "Detalle",   "Línea", "Estado");
            CrearTabla(dgvSimbolos,  "Identificador", "Categoría", "Tipo dato", "Valor", "Línea", "Ámbito");
            CrearTabla(dgvErrores,   "Fase", "Línea", "Columna", "Descripción del error", "Causa", "Corrección sugerida");
            dgvErrores.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(139, 0, 0);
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
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 255);
            dgv.ColumnHeadersDefaultCellStyle.BackColor   = Color.FromArgb(46, 70, 146);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor   = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font        = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgv.EnableHeadersVisualStyles = false;
        }

        //  BOTÓN COMPILAR — orquesta todas las fases
        private void btnAnalizar_Click(object sender, EventArgs e)
        {
            // Limpiar todo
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

            // Ejecutar fases en orden
            FaseLexico(codigo);      // 1. Tokenización
            FaseSimbolos();          // 4. Tabla de símbolos (antes del semántico)
            FaseSintactico();        // 2. Gramática y estructura
            FaseSemantico();         // 3. Significado y tipos
            ValidarSimbolos();       // Errores específicos de símbolos

            // Volcar resultados en tablas
            foreach (Token t in tokens)
            {
                int idx = dgvTokens.Rows.Add(t.Tipo, t.Lexema, t.Linea, t.Columna, t.Indice);
                dgvTokens.Rows[idx].Cells[0].Style.ForeColor = ColorToken(t.Tipo);
                dgvTokens.Rows[idx].Cells[0].Style.Font = new Font(dgvTokens.Font, FontStyle.Bold);
                if (t.Tipo == "ERROR")
                    dgvTokens.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 220, 220);
            }

            foreach (string[] f in sint)  FilaColorEstado(dgvSintactico, f, 3);
            foreach (string[] f in sem)   FilaColorEstado(dgvSemantico,  f, 3);

            foreach (string[] f in simb)
                dgvSimbolos.Rows.Add(f);

            foreach (string[] f in errores)
            {
                int idx = dgvErrores.Rows.Add(f);
                Color bgErr = f[0] == "Léxico"    ? Color.FromArgb(255, 235, 235) :
                              f[0] == "Sintáctico" ? Color.FromArgb(255, 245, 220) :
                              f[0] == "Semántico"  ? Color.FromArgb(235, 235, 255) :
                                                     Color.FromArgb(235, 255, 235);
                dgvErrores.Rows[idx].DefaultCellStyle.BackColor = bgErr;
                dgvErrores.Rows[idx].DefaultCellStyle.ForeColor = Color.FromArgb(80, 0, 0);
                // Resaltar la fase con su propio color
                dgvErrores.Rows[idx].Cells[0].Style.BackColor =
                    f[0] == "Léxico"    ? Color.FromArgb(180, 0, 0) :
                    f[0] == "Sintáctico"? Color.FromArgb(160, 100, 0) :
                    f[0] == "Semántico" ? Color.FromArgb(46, 70, 146) :
                                          Color.FromArgb(0, 100, 0);
                dgvErrores.Rows[idx].Cells[0].Style.ForeColor = Color.White;
                dgvErrores.Rows[idx].Cells[0].Style.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            }

            // Mensaje de resultado 
            int nErr = errores.Count;
            int nWar = 0;
            foreach (string[] f in sem) if (f.Length > 3 && f[3].Contains("⚠️")) nWar++;

            if (nErr == 0 && nWar == 0)
            {
                lblResultado.Text      = "✅  " + tokens.Count + " tokens — Compilación exitosa. Sin errores.";
                lblResultado.ForeColor = Color.FromArgb(0, 120, 0);
                lblResultado.BackColor = Color.FromArgb(220, 255, 220);
            }
            else if (nErr == 0 && nWar > 0)
            {
                lblResultado.Text      = "⚠️  " + tokens.Count + " tokens — " + nWar + " advertencia(s). Sin errores críticos.";
                lblResultado.ForeColor = Color.FromArgb(140, 100, 0);
                lblResultado.BackColor = Color.FromArgb(255, 250, 200);
            }
            else
            {
                lblResultado.Text      = "❌  " + nErr + " error(es)   |   " + tokens.Count + " tokens — Ver pestaña Errores";
                lblResultado.ForeColor = Color.FromArgb(160, 0, 0);
                lblResultado.BackColor = Color.FromArgb(255, 220, 220);
                tabControl.SelectedTab = tabErrores;
            }
        }

        //  FASE 1 — ANÁLISIS LÉXICO
        //  Lee carácter por carácter y produce tokens clasificados
        void FaseLexico(string txt)
        {
            int i = 0, linea = 1, col = 1;

            while (i < txt.Length)
            {
                char c = txt[i];

                // Salto de línea
                if (c == '\n') { linea++; col = 1; i++; continue; }

                // Retorno de carro y tabulación
                if (c == '\r') { i++; continue; }
                if (c == '\t') { col += 4; i++; continue; }

                // Espacios en blanco
                if (c == ' ') { col++; i++; continue; }

                // Comentario de línea (#) 
                if (c == '#')
                {
                    int ci = col, ii = i;
                    var lex = new StringBuilder();
                    while (i < txt.Length && txt[i] != '\n')
                    { lex.Append(txt[i]); i++; col++; }
                    tokens.Add(new Token("COMENTARIO", lex.ToString(), linea, ci, ii));
                    continue;
                }

                // Cadenas de texto triples (""" o ''')
                if (i + 2 < txt.Length &&
                    ((c == '"'  && txt[i+1] == '"'  && txt[i+2] == '"') ||
                     (c == '\'' && txt[i+1] == '\'' && txt[i+2] == '\'')))
                {
                    char q = c;
                    int ci = col, ii = i, liIni = linea;
                    var lex = new StringBuilder();
                    lex.Append(c); lex.Append(c); lex.Append(c);
                    i += 3; col += 3;
                    bool cerrada = false;
                    while (i < txt.Length)
                    {
                        if (i + 2 < txt.Length && txt[i] == q && txt[i+1] == q && txt[i+2] == q)
                        {
                            lex.Append(q); lex.Append(q); lex.Append(q);
                            i += 3; col += 3; cerrada = true; break;
                        }
                        if (txt[i] == '\n') { linea++; col = 1; }
                        lex.Append(txt[i]); i++; col++;
                    }
                    if (!cerrada)
                        NuevoError("Sintáctico", liIni, ci,
                            "Cadena triple sin cerrar",
                            "La cadena con \"\"\" o ''' fue abierta pero nunca cerrada",
                            "Agrega el cierre " + q + q + q + " al final del bloque de texto");
                    tokens.Add(new Token("CADENA", lex.ToString(), liIni, ci, ii));
                    continue;
                }

                // Cadenas de texto simples (" o ')
                if (c == '"' || c == '\'')
                {
                    char q = c;
                    int ci = col, ii = i, liIni = linea;
                    var lex = new StringBuilder();
                    lex.Append(c); i++; col++;
                    bool cerrada = false;
                    while (i < txt.Length && txt[i] != '\n')
                    {
                        if (txt[i] == '\\' && i + 1 < txt.Length)
                        {
                            lex.Append(txt[i]); lex.Append(txt[i+1]);
                            i += 2; col += 2; continue;
                        }
                        if (txt[i] == q) { lex.Append(txt[i]); i++; col++; cerrada = true; break; }
                        lex.Append(txt[i]); i++; col++;
                    }
                    if (!cerrada)
                        NuevoError("Sintáctico", liIni, ci,
                            "Cadena sin cerrar (falta la comilla " + q + " de cierre)",
                            "La cadena fue abierta con " + q + " pero nunca se cerró en la misma línea",
                            "Agrega " + q + " al final del texto: " + lex.ToString().TrimStart(q) + q);
                    tokens.Add(new Token("CADENA", lex.ToString(), liIni, ci, ii));
                    continue;
                }

                // Identificadores y palabras reservadas
                if (char.IsLetter(c) || c == '_')
                {
                    int ci = col, ii = i;
                    var lex = new StringBuilder();
                    while (i < txt.Length && (char.IsLetterOrDigit(txt[i]) || txt[i] == '_'))
                    { lex.Append(txt[i]); i++; col++; }
                    string lexStr = lex.ToString();
                    string tipo   = Reservadas.Contains(lexStr) ? "RESERVADO" : "IDENTIFICADOR";
                    tokens.Add(new Token(tipo, lexStr, linea, ci, ii));
                    continue;
                }

                // Números enteros y flotantes
                if (char.IsDigit(c))
                {
                    int ci = col, ii = i;
                    var lex = new StringBuilder();
                    bool esFloat = false, hayError = false;
                    int  puntos  = 0;

                    // Prefijos especiales: 0x, 0b, 0o
                    if (c == '0' && i + 1 < txt.Length &&
                        (txt[i+1] == 'x' || txt[i+1] == 'X' ||
                         txt[i+1] == 'b' || txt[i+1] == 'B' ||
                         txt[i+1] == 'o' || txt[i+1] == 'O'))
                    {
                        lex.Append(txt[i]); lex.Append(txt[i+1]); i += 2; col += 2;
                        while (i < txt.Length && (char.IsLetterOrDigit(txt[i])))
                        { lex.Append(txt[i]); i++; col++; }
                        tokens.Add(new Token("NUMERO_INT", lex.ToString(), linea, ci, ii));
                        continue;
                    }

                    while (i < txt.Length && (char.IsDigit(txt[i]) || txt[i] == '.' || txt[i] == '_'))
                    {
                        if (txt[i] == '.') { puntos++; if (puntos > 1) hayError = true; esFloat = true; }
                        if (txt[i] != '_') lex.Append(txt[i]);
                        i++; col++;
                    }
                    // Sufijo 'e' para notación científica: 1e10, 3.14e-2
                    if (i < txt.Length && (txt[i] == 'e' || txt[i] == 'E'))
                    {
                        esFloat = true; lex.Append(txt[i]); i++; col++;
                        if (i < txt.Length && (txt[i] == '+' || txt[i] == '-'))
                        { lex.Append(txt[i]); i++; col++; }
                        while (i < txt.Length && char.IsDigit(txt[i]))
                        { lex.Append(txt[i]); i++; col++; }
                    }
                    // Sufijo 'j' para números complejos: 3j, 2.5j
                    if (i < txt.Length && (txt[i] == 'j' || txt[i] == 'J'))
                    { lex.Append(txt[i]); i++; col++; esFloat = true; }

                    string lexN = lex.ToString().TrimEnd('.');
                    if (hayError)
                    {
                        NuevoError("Léxico", linea, ci,
                            "Número mal formado '" + lex + "'",
                            "Un número no puede tener más de un punto decimal",
                            "Corrige el número: " + lexN.Split('.')[0] + "." + lexN.Split('.')[1]);
                        tokens.Add(new Token("ERROR", lex.ToString(), linea, ci, ii));
                    }
                    else
                        tokens.Add(new Token(esFloat ? "NUMERO_FLOAT" : "NUMERO_INT", lexN, linea, ci, ii));
                    continue;
                }

                // Operadores de 3 caracteres
                if (i + 2 < txt.Length)
                {
                    string tres = "" + c + txt[i+1] + txt[i+2];
                    if (tres == "**=" || tres == "//=" || tres == "<<=" || tres == ">>=")
                    { tokens.Add(new Token("OPERADOR", tres, linea, col, i)); i += 3; col += 3; continue; }
                }

                // Operadores de 2 caracteres
                if (i + 1 < txt.Length)
                {
                    string dos = "" + c + txt[i+1];
                    if (dos == "==" || dos == "!=" || dos == "<=" || dos == ">=" ||
                        dos == "**" || dos == "//" || dos == "+=" || dos == "-=" ||
                        dos == "*=" || dos == "/=" || dos == "%=" || dos == "->" ||
                        dos == ":=" || dos == "<<" || dos == ">>" || dos == "&=" ||
                        dos == "|=" || dos == "^=" || dos == "@=")
                    { tokens.Add(new Token("OPERADOR", dos, linea, col, i)); i += 2; col += 2; continue; }
                }

                // Operadores de 1 carácter
                if ("+-*/%=<>!&|^~@".IndexOf(c) >= 0)
                { tokens.Add(new Token("OPERADOR", "" + c, linea, col, i)); i++; col++; continue; }

                // Delimitadores
                if ("()[]{}:;,.".IndexOf(c) >= 0)
                { tokens.Add(new Token("DELIMITADOR", "" + c, linea, col, i)); i++; col++; continue; }

                // Carácter no reconocido — ERROR LÉXICO
                NuevoError("Léxico", linea, col,
                    "Carácter ilegal '" + c + "' (código ASCII " + (int)c + ")",
                    "El símbolo '" + c + "' no existe en la sintaxis de Python",
                    "Elimina o reemplaza el carácter '" + c + "' en la línea " + linea);
                tokens.Add(new Token("ERROR", "" + c, linea, col, i));
                i++; col++;
            }
        }

        //  FASE 4 — TABLA DE SÍMBOLOS
        //  Registra variables, funciones, clases, parámetros, imports, etc.
        //  Se ejecuta ANTES del semántico para que pueda consultar los símbolos.
        void FaseSimbolos()
        {
            string ambitoActual = "Global";

            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];

                // def nombre(params)
                if (Es(t, "RESERVADO", "def") && i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    string nom = tokens[i+1].Lexema;
                    ambitoActual = nom;

                    // Recolectar parámetros para mostrar firma completa
                    var paramsList = new List<string>();
                    int j = i + 2;
                    if (j < tokens.Count && tokens[j].Lexema == "(")
                    {
                        j++;
                        while (j < tokens.Count && tokens[j].Lexema != ")")
                        {
                            if (tokens[j].Tipo == "IDENTIFICADOR" && tokens[j].Lexema != "self")
                            {
                                paramsList.Add(tokens[j].Lexema);
                                if (!ExisteEnSimbolos(tokens[j].Lexema))
                                    AgregarSimbolo(tokens[j].Lexema, "Parámetro", "param", "?", "" + tokens[j].Linea, nom);
                            }
                            j++;
                        }
                    }
                    string firma = "def " + nom + "(" + string.Join(", ", paramsList) + ")";
                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, "Función", "función", "callable", "" + t.Linea, "Global");
                    else
                        ActualizarSimbolo(nom, firma, "callable");
                    continue;
                }

                // class NombreClase
                if (Es(t, "RESERVADO", "class") && i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    string nom = tokens[i+1].Lexema;
                    ambitoActual = nom;
                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, "Clase", "class", "type", "" + t.Linea, "Global");
                    continue;
                }

                // Asignación simple: var = valor 
                if (t.Tipo == "IDENTIFICADOR" && Sigue(i, "=") && !Sigue2(i, "=") && i + 2 < tokens.Count)
                {
                    string nom = t.Lexema;
                    Token  valTok = tokens[i + 2];
                    string val    = valTok.Lexema;
                    string tipVal = TipoDato(valTok);

                    // Detectar listas, tuplas, diccionarios, sets
                    if (val == "[")       tipVal = "list";
                    else if (val == "(")  tipVal = "tuple";
                    else if (val == "{")  tipVal = "dict/set";
                    else if (val == "-" && i + 3 < tokens.Count && tokens[i+3].Tipo.StartsWith("NUMERO"))
                    { val = "-" + tokens[i+3].Lexema; tipVal = TipoDato(tokens[i+3]); }

                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, "Variable", "variable", tipVal, "" + t.Linea, ambitoActual);
                    else
                        ActualizarSimbolo(nom, val, tipVal);
                    continue;
                }

                // Asignaciones aumentadas (+=, -=, etc.)
                if (t.Tipo == "IDENTIFICADOR" && i + 1 < tokens.Count && OpsAugmentadas.Contains(tokens[i+1].Lexema))
                {
                    string nom = t.Lexema;
                    string op  = tokens[i+1].Lexema;
                    string val = (i + 2 < tokens.Count) ? op + tokens[i+2].Lexema : op + "?";
                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, "Variable", "variable", "?", "" + t.Linea, ambitoActual);
                    else
                        ActualizarSimbolo(nom, val, "?");
                }

                // for variable in iterable
                if (Es(t, "RESERVADO", "for") && i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    string nom = tokens[i+1].Lexema;
                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, "Iterador (for)", "variable", "?", "" + t.Linea, ambitoActual);
                    continue;
                }

                // import módulo
                if (Es(t, "RESERVADO", "import") && i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    // Manejar: import a, b, c  y  import a as b
                    int j = i + 1;
                    while (j < tokens.Count && tokens[j].Linea == t.Linea)
                    {
                        if (tokens[j].Tipo == "IDENTIFICADOR")
                        {
                            string nomMod = tokens[j].Lexema;
                            // Verificar alias: import mod as alias
                            if (j + 2 < tokens.Count && Es(tokens[j+1], "RESERVADO", "as") && tokens[j+2].Tipo == "IDENTIFICADOR")
                            {
                                string alias = tokens[j+2].Lexema;
                                if (!ExisteEnSimbolos(alias))
                                    AgregarSimbolo(alias, "Módulo (alias)", "import", "module", "" + t.Linea, "Global");
                                j += 3; continue;
                            }
                            if (!ExisteEnSimbolos(nomMod))
                                AgregarSimbolo(nomMod, "Módulo", "import", "module", "" + t.Linea, "Global");
                        }
                        j++;
                    }
                    continue;
                }

                // from módulo import nombre
                if (Es(t, "RESERVADO", "from") && i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    string modNom = tokens[i+1].Lexema;
                    if (!ExisteEnSimbolos(modNom))
                        AgregarSimbolo(modNom, "Módulo (from)", "from import", "module", "" + t.Linea, "Global");
                    // Registrar los nombres importados
                    int j = i + 2;
                    while (j < tokens.Count && tokens[j].Linea == t.Linea)
                    {
                        if (Es(tokens[j], "RESERVADO", "import")) { j++; continue; }
                        if (tokens[j].Tipo == "IDENTIFICADOR")
                        {
                            string nomImp = tokens[j].Lexema;
                            if (!ExisteEnSimbolos(nomImp))
                                AgregarSimbolo(nomImp, "Import (from)", "from "+modNom, "?", "" + t.Linea, "Global");
                        }
                        j++;
                    }
                    continue;
                }

                // with expr as var
                if (Es(t, "RESERVADO", "with"))
                {
                    // Buscar el alias "as nombre"
                    int j = i + 1;
                    while (j < tokens.Count && tokens[j].Linea == t.Linea)
                    {
                        if (Es(tokens[j], "RESERVADO", "as") && j + 1 < tokens.Count && tokens[j+1].Tipo == "IDENTIFICADOR")
                        {
                            string alias = tokens[j+1].Lexema;
                            if (!ExisteEnSimbolos(alias))
                                AgregarSimbolo(alias, "Contexto (with)", "with as", "?", "" + t.Linea, ambitoActual);
                        }
                        j++;
                    }
                    continue;
                }

                // except TipoError as variable
                if (Es(t, "RESERVADO", "except"))
                {
                    int j = i + 1;
                    while (j < tokens.Count && tokens[j].Linea == t.Linea)
                    {
                        if (Es(tokens[j], "RESERVADO", "as") && j + 1 < tokens.Count && tokens[j+1].Tipo == "IDENTIFICADOR")
                        {
                            string varExc = tokens[j+1].Lexema;
                            if (!ExisteEnSimbolos(varExc))
                                AgregarSimbolo(varExc, "Excepción (except)", "except as", "Exception", "" + t.Linea, ambitoActual);
                        }
                        j++;
                    }
                    continue;
                }

                // global / nonlocal nombre
                if ((Es(t, "RESERVADO", "global") || Es(t, "RESERVADO", "nonlocal")) &&
                    i + 1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR")
                {
                    string nom = tokens[i+1].Lexema;
                    string cat = Es(t, "RESERVADO", "global") ? "Global (global)" : "No-local (nonlocal)";
                    if (!ExisteEnSimbolos(nom))
                        AgregarSimbolo(nom, cat, t.Lexema, "?", "" + t.Linea, ambitoActual);
                    continue;
                }

                // variable = lambda params: expr
                // Detecta:  nombre = lambda x: expr
                // El nombre se registra como "Función (lambda)" para que:
                //   1) El semántico no reporte la llamada como "función no definida"
                //   2) Los parámetros del lambda no den "variable no declarada"
                if (Es(t, "RESERVADO", "lambda"))
                {
                    // Recolectar parámetros del lambda hasta el ':'
                    int j = i + 1;
                    while (j < tokens.Count && tokens[j].Lexema != ":" && tokens[j].Linea == t.Linea)
                    {
                        if (tokens[j].Tipo == "IDENTIFICADOR")
                        {
                            string paramLam = tokens[j].Lexema;
                            // El ámbito del parámetro lambda es el nombre de la variable que lo contiene
                            // Buscamos hacia atrás el identificador antes del '='
                            string ambitoLam = ambitoActual;
                            for (int k = i - 1; k >= 0; k--)
                            {
                                if (tokens[k].Tipo == "IDENTIFICADOR" && k + 1 < tokens.Count && tokens[k+1].Lexema == "=")
                                { ambitoLam = tokens[k].Lexema; break; }
                                if (tokens[k].Lexema == "\n" || k < i - 5) break;
                            }
                            if (!ExisteEnSimbolos(paramLam))
                                AgregarSimbolo(paramLam, "Parámetro (lambda)", "lambda param", "?", "" + t.Linea, ambitoLam);
                        }
                        j++;
                    }

                    // Registrar la variable que contiene el lambda como Función
                    // Buscamos: IDENTIFICADOR = lambda  (el identificador está 2 tokens antes)
                    if (i >= 2 && tokens[i-1].Lexema == "=" && tokens[i-2].Tipo == "IDENTIFICADOR")
                    {
                        string nomLam = tokens[i-2].Lexema;
                        // Actualizar su categoría de Variable a Función (lambda)
                        bool encontrado = false;
                        for (int k = 0; k < simb.Count; k++)
                        {
                            if (simb[k][0] == nomLam)
                            {
                                simb[k][1] = "Función (lambda)";
                                simb[k][2] = "lambda";
                                simb[k][3] = "callable";
                                encontrado = true;
                                break;
                            }
                        }
                        if (!encontrado)
                            AgregarSimbolo(nomLam, "Función (lambda)", "lambda", "callable", "" + t.Linea, ambitoActual);
                    }
                    continue;
                }
            }
        }

        //  FASE 2 — ANÁLISIS SINTÁCTICO
        //  Verifica que la estructura gramatical del código sea correcta
        void FaseSintactico()
        {
            VerificarBalance();         // paréntesis, corchetes, llaves
            VerificarIndentacion();     // sangría de bloques Python
            AnalizarEstructuras();      // keywords y su gramática
        }

        // Verificar balance de (), [], {} con pila
        void VerificarBalance()
        {
            var pila    = new Stack<Token>();
            var cierres = new Dictionary<char, char> { {')', '('}, {']', '['}, {'}', '{'} };
            var apert   = new HashSet<char> { '(', '[', '{' };

            foreach (Token t in tokens)
            {
                if (t.Tipo != "DELIMITADOR" || t.Lexema.Length != 1) continue;
                char ch = t.Lexema[0];

                if (apert.Contains(ch))
                {
                    pila.Push(t);
                }
                else if (cierres.ContainsKey(ch))
                {
                    if (pila.Count == 0)
                    {
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'" + ch + "' sin apertura correspondiente",
                            "Se encontró '" + ch + "' pero no existe '" + cierres[ch] + "' previo que lo abra",
                            "Elimina '" + ch + "' o agrega '" + cierres[ch] + "' antes");
                    }
                    else
                    {
                        Token top = pila.Pop();
                        if (top.Lexema[0] != cierres[ch])
                        {
                            string ciCorrect = top.Lexema[0] == '(' ? ")" : top.Lexema[0] == '[' ? "]" : "}";
                            NuevoError("Sintáctico", t.Linea, t.Columna,
                                "Delimitador '" + ch + "' no coincide: se esperaba '" + ciCorrect + "'",
                                "Se abrió '" + top.Lexema + "' en línea " + top.Linea + " pero se cerró con '" + ch + "'",
                                "Cambia '" + ch + "' por '" + ciCorrect + "' o corrige la apertura en línea " + top.Linea);
                        }
                    }
                }
            }

            while (pila.Count > 0)
            {
                Token t = pila.Pop();
                string c = t.Lexema[0] == '(' ? ")" : t.Lexema[0] == '[' ? "]" : "}";
                NuevoError("Sintáctico", t.Linea, t.Columna,
                    "'" + t.Lexema + "' abierto en línea " + t.Linea + " nunca fue cerrado",
                    "Todo '" + t.Lexema + "' debe tener su cierre '" + c + "' correspondiente",
                    "Agrega '" + c + "' para cerrar el '" + t.Lexema + "' de la línea " + t.Linea);
            }
        }

        // Verificar indentación básica de Python
        // Python requiere que los bloques después de : estén indentados.
        // Detectamos líneas de bloque sin indentación.
        void VerificarIndentacion()
        {
            string[] lineas = rtbCodigo.Text.Split('\n');
            bool esperaIndent = false;
            int  nivelEsperado = 0;

            for (int n = 0; n < lineas.Length; n++)
            {
                string lin = lineas[n];
                if (lin.Trim() == "" || lin.TrimStart().StartsWith("#")) continue;

                int espacios = lin.Length - lin.TrimStart().Length;
                string contenido = lin.Trim();

                // Línea anterior terminó en ':' → la siguiente debe estar indentada
                if (esperaIndent)
                {
                    if (espacios <= nivelEsperado && contenido != "")
                    {
                        NuevoError("Sintáctico", n + 1, 1,
                            "Bloque sin indentación después de ':'",
                            "Python requiere que las instrucciones dentro de un bloque (def, if, for, etc.) estén indentadas con 4 espacios",
                            "Agrega 4 espacios al inicio de la línea " + (n + 1) + " para crear el bloque");
                    }
                    esperaIndent = false;
                }

                // Verificar si esta línea termina en ':'  (bloque nuevo)
                // Filtrar cadenas y comentarios para evitar falsos positivos
                string sinStrings = QuitarCadenasYComentarios(contenido);
                if (sinStrings.TrimEnd().EndsWith(":"))
                {
                    esperaIndent    = true;
                    nivelEsperado   = espacios;
                }
            }
        }

        // Quita cadenas y comentarios de una línea para análisis sintáctico seguro
        string QuitarCadenasYComentarios(string linea)
        {
            var sb   = new StringBuilder();
            int i    = 0;
            bool enCad = false;
            char qChar = '"';
            while (i < linea.Length)
            {
                char c = linea[i];
                if (!enCad && (c == '"' || c == '\'')) { enCad = true; qChar = c; i++; continue; }
                if (enCad && c == qChar) { enCad = false; i++; continue; }
                if (enCad) { i++; continue; }
                if (c == '#') break;
                sb.Append(c); i++;
            }
            return sb.ToString();
        }

        // Analizar palabras clave y su gramática
        void AnalizarEstructuras()
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];

                // def nombre(params)
                if (Es(t, "RESERVADO", "def"))
                {
                    bool tN = i+1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR";
                    bool tA = tN && i+2 < tokens.Count && tokens[i+2].Lexema == "(";
                    bool tC = HayEnLinea(i, ")");
                    bool tK = HayEnLinea(i, ":");
                    string nom = tN ? tokens[i+1].Lexema : "?";

                    if (tN && tA && tC && tK)
                        sint.Add(R("def " + nom + "(...):", "Definición de función", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        string detalle = !tN ? "Falta nombre de función" :
                                         !tA ? "Falta '(' después del nombre" :
                                         !tC ? "Falta ')' para cerrar parámetros" : "Falta ':' al final";
                        sint.Add(R("def ...", detalle, "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Definición de función incorrecta: " + detalle,
                            "La sintaxis correcta de una función en Python es: def nombre(parámetros):",
                            "Escríbela así: def " + nom + "(parámetros):");
                    }
                    continue;
                }

                // if / elif condición
                if (Es(t, "RESERVADO", "if") || Es(t, "RESERVADO", "elif"))
                {
                    bool hayCondi = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea && tokens[i+1].Lexema != ":";
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayCondi && hayColon)
                        sint.Add(R(t.Lexema + " condición:", "Estructura condicional", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        string det = !hayCondi ? "Falta la condición" : "Falta ':' al final";
                        sint.Add(R(t.Lexema + " ...", det, "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'" + t.Lexema + "' mal escrito: " + det,
                            "Todo '" + t.Lexema + "' necesita una condición y terminar con ':'",
                            "Escríbelo así: " + t.Lexema + " condicion:");
                    }
                    continue;
                }

                // else
                if (Es(t, "RESERVADO", "else"))
                {
                    bool hayColon = HayEnLinea(i, ":");
                    // Verificar que haya un if/elif previo
                    bool hayIfPrev = HayReservadaAntes(i, "if") || HayReservadaAntes(i, "elif");
                    if (!hayIfPrev)
                    {
                        sint.Add(R("else:", "else sin if/elif previo", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'else' sin 'if' o 'elif' previo",
                            "'else' solo puede aparecer después de un bloque 'if' o 'elif'",
                            "Coloca un 'if condicion:' antes del 'else'");
                    }
                    else if (!hayColon)
                    {
                        sint.Add(R("else", "Falta ':'", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Falta ':' después de 'else'",
                            "'else' siempre va seguido de ':'",
                            "Escríbelo así: else:");
                    }
                    else
                        sint.Add(R("else:", "Rama alternativa", "" + t.Linea, "✅ Correcto"));
                    continue;
                }

                // while condición
                if (Es(t, "RESERVADO", "while"))
                {
                    bool hayCondi = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea && tokens[i+1].Lexema != ":";
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayCondi && hayColon)
                        sint.Add(R("while condición:", "Bucle while", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        string det = !hayCondi ? "Falta la condición" : "Falta ':' al final";
                        sint.Add(R("while ...", det, "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'while' mal escrito: " + det,
                            "El bucle while necesita una condición y terminar con ':'",
                            "Escríbelo así: while condicion:");
                    }
                    continue;
                }

                // for variable in iterable
                if (Es(t, "RESERVADO", "for"))
                {
                    bool hayVar   = i+1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR";
                    bool hayIn    = HayEnLinea(i, "in");
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayVar && hayIn && hayColon)
                        sint.Add(R("for var in iterable:", "Bucle for", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        string det = !hayVar ? "Falta la variable de iteración" :
                                     !hayIn  ? "Falta la palabra 'in'" : "Falta ':' al final";
                        sint.Add(R("for ...", det, "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'for' mal escrito: " + det,
                            "El bucle for requiere: for variable in iterable:",
                            "Escríbelo así: for variable in iterable:");
                    }
                    continue;
                }

                // class Nombre
                if (Es(t, "RESERVADO", "class"))
                {
                    bool tN = i+1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR";
                    bool tK = HayEnLinea(i, ":");
                    string nom = tN ? tokens[i+1].Lexema : "?";
                    if (tN && tK)
                        sint.Add(R("class " + nom + ":", "Definición de clase", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        string det = !tN ? "Falta nombre de clase" : "Falta ':' al final";
                        sint.Add(R("class ...", det, "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Clase mal definida: " + det,
                            "La sintaxis de una clase es: class NombreClase: (o class Nombre(Base):)",
                            "Escríbela así: class " + nom + ":");
                    }
                    continue;
                }

                // try: / finally: / else: dentro de try
                if (Es(t, "RESERVADO", "try") || Es(t, "RESERVADO", "finally"))
                {
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayColon)
                        sint.Add(R(t.Lexema + ":", "Manejo de excepciones", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R(t.Lexema, "Falta ':'", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Falta ':' después de '" + t.Lexema + "'",
                            "'" + t.Lexema + "' siempre va seguido de ':'",
                            "Escríbelo así: " + t.Lexema + ":");
                    }
                    continue;
                }

                // except [Tipo] [as var]
                if (Es(t, "RESERVADO", "except"))
                {
                    bool hayColon = HayEnLinea(i, ":");
                    bool hayTry   = HayReservadaAntes(i, "try");
                    if (!hayTry)
                    {
                        sint.Add(R("except:", "except sin try previo", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'except' sin bloque 'try' previo",
                            "'except' solo puede usarse dentro de un bloque try/except",
                            "Agrega 'try:' antes del bloque que puede fallar");
                    }
                    else if (!hayColon)
                    {
                        sint.Add(R("except", "Falta ':'", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Falta ':' después de 'except'",
                            "'except' siempre termina con ':' (puede llevar tipo: except ValueError:)",
                            "Escríbelo así: except: o except TipoError:");
                    }
                    else
                        sint.Add(R("except ...:", "Captura de excepción", "" + t.Linea, "✅ Correcto"));
                    continue;
                }
 
                // with expresión as var
                if (Es(t, "RESERVADO", "with"))
                {
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayColon)
                        sint.Add(R("with ...:", "Gestor de contexto", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("with ...", "Falta ':'", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Falta ':' al final de 'with'",
                            "'with' siempre termina con ':'",
                            "Escríbelo así: with expresion as variable:");
                    }
                    continue;
                }

                // import / from
                if (Es(t, "RESERVADO", "import") || Es(t, "RESERVADO", "from"))
                {
                    bool hayModulo = i+1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR";
                    if (hayModulo)
                        sint.Add(R(t.Lexema + " ...", "Importación de módulo", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R(t.Lexema, "Falta nombre del módulo", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'" + t.Lexema + "' sin nombre de módulo",
                            "Después de '" + t.Lexema + "' debe ir el nombre del módulo a importar",
                            "Escríbelo así: import nombre_modulo o from modulo import algo");
                    }
                    continue;
                }

                // lambda params: expr
                if (Es(t, "RESERVADO", "lambda"))
                {
                    bool hayColon = HayEnLinea(i, ":");
                    if (hayColon)
                        sint.Add(R("lambda ...:", "Función anónima", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("lambda", "Falta ':'", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Falta ':' en expresión lambda",
                            "lambda siempre tiene la forma: lambda parámetros: expresión",
                            "Escríbelo así: lambda x: x + 1");
                    }
                    continue;
                }

                // print(...)
                if (Es(t, "RESERVADO", "print"))
                {
                    bool hayParen = i+1 < tokens.Count && tokens[i+1].Lexema == "(";
                    bool hayCierr = hayParen && HayEnLinea(i+1, ")");
                    if (hayParen && hayCierr)
                        sint.Add(R("print(...)", "Llamada a print", "" + t.Linea, "✅ Correcto"));
                    else if (!hayParen)
                    {
                        sint.Add(R("print", "Falta paréntesis '('", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "print sin paréntesis",
                            "En Python 3, print es una función y requiere paréntesis obligatoriamente",
                            "Escríbelo así: print(\"mensaje\") o print(variable)");
                    }
                    else
                    {
                        sint.Add(R("print(", "Falta ')' de cierre", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "print con paréntesis sin cerrar",
                            "El '(' fue abierto pero no se encontró ')' en la misma línea",
                            "Agrega ')' al final: print(mensaje)");
                    }
                    continue;
                }

                // input(...)
                if (Es(t, "RESERVADO", "input"))
                {
                    bool hayParen = i+1 < tokens.Count && tokens[i+1].Lexema == "(";
                    if (hayParen)
                        sint.Add(R("input(...)", "Llamada a input", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("input", "Falta paréntesis", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "input sin paréntesis",
                            "input es una función y requiere paréntesis",
                            "Escríbelo así: input(\"mensaje: \")");
                    }
                    continue;
                }

                // return [valor]
                if (Es(t, "RESERVADO", "return"))
                {
                    sint.Add(R("return [valor]", "Retorno de función", "" + t.Linea, "✅ Correcto"));
                    continue;
                }

                // pass
                if (Es(t, "RESERVADO", "pass"))
                { sint.Add(R("pass", "Bloque vacío intencional", "" + t.Linea, "✅ Correcto")); continue; }

                // raise
                if (Es(t, "RESERVADO", "raise"))
                {
                    bool hayExc = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea;
                    sint.Add(R("raise [Excepción]", hayExc ? "Lanzar excepción" : "raise solo", "" + t.Linea, "✅ Correcto"));
                    continue;
                }

                // assert condición
                if (Es(t, "RESERVADO", "assert"))
                {
                    bool hayExpr = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea;
                    if (hayExpr)
                        sint.Add(R("assert condición", "Aserción", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("assert", "Sin condición", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'assert' sin condición",
                            "assert necesita una expresión booleana que verificar",
                            "Escríbelo así: assert condicion, 'mensaje de error'");
                    }
                    continue;
                }

                // del variable
                if (Es(t, "RESERVADO", "del"))
                {
                    bool hayObjeto = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea;
                    if (hayObjeto)
                        sint.Add(R("del variable", "Eliminación de variable", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("del", "Sin objetivo", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'del' sin objetivo",
                            "'del' necesita especificar qué variable o elemento eliminar",
                            "Escríbelo así: del nombre_variable o del lista[indice]");
                    }
                    continue;
                }

                // global / nonlocal
                if (Es(t, "RESERVADO", "global") || Es(t, "RESERVADO", "nonlocal"))
                {
                    bool hayNom = i+1 < tokens.Count && tokens[i+1].Tipo == "IDENTIFICADOR";
                    if (hayNom)
                        sint.Add(R(t.Lexema + " variable", "Declaración de ámbito", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R(t.Lexema, "Falta nombre de variable", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'" + t.Lexema + "' sin nombre de variable",
                            "Después de '" + t.Lexema + "' debe ir el nombre de la variable",
                            "Escríbelo así: " + t.Lexema + " nombre_variable");
                    }
                    continue;
                }

                // yield [valor]
                if (Es(t, "RESERVADO", "yield"))
                { sint.Add(R("yield [valor]", "Generador", "" + t.Linea, "✅ Correcto")); continue; }

                // await expresión
                if (Es(t, "RESERVADO", "await"))
                {
                    bool hayExpr = i+1 < tokens.Count && tokens[i+1].Linea == t.Linea;
                    if (hayExpr)
                        sint.Add(R("await expr", "Expresión asíncrona", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("await", "Sin expresión", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'await' sin expresión",
                            "'await' necesita una expresión awaitable",
                            "Escríbelo así: await funcion_asincrona()");
                    }
                    continue;
                }

                // async def
                if (Es(t, "RESERVADO", "async"))
                {
                    bool sigDef = i+1 < tokens.Count && Es(tokens[i+1], "RESERVADO", "def");
                    if (sigDef)
                        sint.Add(R("async def ...", "Función asíncrona", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R("async", "Uso incorrecto de async", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "'async' sin 'def'",
                            "'async' solo se usa antes de 'def' para declarar funciones asíncronas",
                            "Escríbelo así: async def nombre():");
                    }
                    continue;
                }

                // Asignación: variable = valor
                if (t.Tipo == "IDENTIFICADOR" && Sigue(i, "=") && !Sigue2(i, "="))
                {
                    bool hayVal = i+2 < tokens.Count && tokens[i+2].Linea == t.Linea;
                    if (hayVal)
                        sint.Add(R(t.Lexema + " = valor", "Asignación de variable", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R(t.Lexema + " =", "Sin valor asignado", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Asignación incompleta: '" + t.Lexema + " =' sin valor",
                            "El operador '=' necesita un valor a la derecha",
                            "Asigna un valor: " + t.Lexema + " = 0  o  " + t.Lexema + " = \"texto\"");
                    }
                    continue;
                }

                // Operadores de asignación aumentada
                if (t.Tipo == "IDENTIFICADOR" && i+1 < tokens.Count && OpsAugmentadas.Contains(tokens[i+1].Lexema))
                {
                    bool hayVal = i+2 < tokens.Count && tokens[i+2].Linea == t.Linea;
                    string op = tokens[i+1].Lexema;
                    if (hayVal)
                        sint.Add(R(t.Lexema + " " + op + " valor", "Asignación aumentada", "" + t.Linea, "✅ Correcto"));
                    else
                    {
                        sint.Add(R(t.Lexema + " " + op, "Sin valor", "" + t.Linea, "❌ Error"));
                        NuevoError("Sintáctico", t.Linea, t.Columna,
                            "Asignación aumentada '" + op + "' sin valor",
                            "El operador '" + op + "' necesita un valor a la derecha",
                            "Escríbelo así: " + t.Lexema + " " + op + " 1");
                    }
                    continue;
                }
            }
        }

        //  FASE 3 — ANÁLISIS SEMÁNTICO
        //  Verifica el significado lógico del código: tipos, contextos, alcances
        void FaseSemantico()
        {
            // Rastrear si estamos dentro de un bucle (para break/continue)
            bool dentroDeBucle   = false;
            bool dentroFuncion   = false;

            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];

                // Actualizar contexto de bucle y función
                if (Es(t, "RESERVADO", "for")   || Es(t, "RESERVADO", "while"))  dentroDeBucle = true;
                if (Es(t, "RESERVADO", "def")    || Es(t, "RESERVADO", "async"))  dentroFuncion = true;

                // Verificar identificadores usados
                if (t.Tipo == "IDENTIFICADOR")
                {
                    bool eDecl    = Sigue(i, "=") && !Sigue2(i, "=");
                    bool eAug     = i+1 < tokens.Count && OpsAugmentadas.Contains(tokens[i+1].Lexema);
                    // ePar solo excluye parámetros de DEFINICIÓN de función (def f(param))
                    // NO excluye argumentos de llamada (print(var)) — esos SÍ deben verificarse
                    bool ePar     = i > 0 && tokens[i-1].Lexema == "(" &&
                                    i > 1 && (Es(tokens[i-2], "RESERVADO", "def") ||
                                              tokens[i-2].Tipo == "IDENTIFICADOR" && i > 2 && Es(tokens[i-3], "RESERVADO", "def"));
                    bool eSep     = i > 0 && tokens[i-1].Lexema == "," &&
                                    // Solo excluir si la coma está en parámetros de def
                                    HayReservadaEnLineaAntes(i, "def");
                    bool eDefN    = i > 0 && Es(tokens[i-1], "RESERVADO", "def");
                    bool eClsN    = i > 0 && Es(tokens[i-1], "RESERVADO", "class");
                    bool eLlam    = i+1 < tokens.Count && tokens[i+1].Lexema == "(";
                    bool eMiem    = i > 0 && tokens[i-1].Lexema == ".";
                    bool eDot     = i+1 < tokens.Count && tokens[i+1].Lexema == ".";
                    bool eImp     = i > 0 && (Es(tokens[i-1],"RESERVADO","import") || Es(tokens[i-1],"RESERVADO","from") || Es(tokens[i-1],"RESERVADO","as"));
                    bool eFor     = i > 0 && Es(tokens[i-1], "RESERVADO", "for");
                    bool eIn      = i > 0 && Es(tokens[i-1], "RESERVADO", "in");
                    bool eAs      = i > 0 && Es(tokens[i-1], "RESERVADO", "as");
                    bool eGlb     = i > 0 && (Es(tokens[i-1],"RESERVADO","global") || Es(tokens[i-1],"RESERVADO","nonlocal"));
                    bool eDel     = i > 0 && Es(tokens[i-1], "RESERVADO", "del");
                    bool eBuiltin = Reservadas.Contains(t.Lexema);
                    bool eRaise   = i > 0 && Es(tokens[i-1], "RESERVADO", "raise");
                    bool eExcept  = i > 0 && Es(tokens[i-1], "RESERVADO", "except");
                    bool eWith    = i > 0 && Es(tokens[i-1], "RESERVADO", "with");
                    bool eLambda  = i > 0 && Es(tokens[i-1], "RESERVADO", "lambda");
                    bool eDecorat = i > 0 && tokens[i-1].Lexema == "@";

                    bool soloUso = !eDecl && !eAug && !ePar && !eSep && !eDefN && !eClsN &&
                                   !eLlam && !eMiem && !eImp && !eFor && !eIn && !eAs &&
                                   !eGlb && !eDel && !eBuiltin && !eDot && !eRaise &&
                                   !eExcept && !eWith && !eLambda && !eDecorat;

                    if (soloUso || eAug)
                    {
                        if (ExisteEnSimbolos(t.Lexema) || eBuiltin)
                            sem.Add(R("Variable/ID declarado", t.Lexema, "" + t.Linea, "✅ OK"));
                        else
                        {
                            sem.Add(R("Identificador no declarado", t.Lexema, "" + t.Linea, "❌ Error"));
                            NuevoError("Semántico", t.Linea, t.Columna,
                                "Identificador '" + t.Lexema + "' usado sin declaración previa",
                                "'" + t.Lexema + "' nunca fue asignado ni definido antes de este uso",
                                "Decláralo antes: " + t.Lexema + " = valor  o  def " + t.Lexema + "():");
                        }
                    }
                }

                // Compatibilidad de tipos en operaciones
                // + entre número y cadena
                if (Es(t, "OPERADOR", "+") && i > 0 && i+1 < tokens.Count)
                {
                    Token izq = tokens[i-1], der = tokens[i+1];
                    string tI = ObtenerTipoReal(izq), tD = ObtenerTipoReal(der);
                    bool iNum = tI == "Entero" || tI == "Flotante";
                    bool dNum = tD == "Entero" || tD == "Flotante";
                    bool iCad = tI == "Cadena", dCad = tD == "Cadena";
                    bool iBool= tI == "Booleano", dBool = tD == "Booleano";

                    if ((iNum && dCad) || (iCad && dNum))
                    {
                        sem.Add(R("Tipos incompatibles (+)", izq.Lexema + " + " + der.Lexema, "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "No se puede sumar " + tI + " con " + tD,
                            "El operador '+' con número y cadena es inválido en Python (sin conversión explícita)",
                            "Convierte primero: str(" + (iNum ? izq.Lexema : der.Lexema) + ") + " + (iNum ? der.Lexema : izq.Lexema));
                    }
                    else if (iBool && dCad || iCad && dBool)
                    {
                        sem.Add(R("Tipos dudosos (+)", izq.Lexema + " + " + der.Lexema, "" + t.Linea, "⚠️ Advertencia"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "Sumar Booleano con Cadena puede dar resultado inesperado",
                            "True es internamente 1 en Python, puede dar resultados no deseados",
                            "Convierte el booleano: str(" + (iBool ? izq.Lexema : der.Lexema) + ") + " + (iBool ? der.Lexema : izq.Lexema));
                    }
                    else if (tI != "?" && tD != "?" && tI != "Variable" && tD != "Variable")
                        sem.Add(R("Operación válida (+)", izq.Lexema + " + " + der.Lexema, "" + t.Linea, "✅ OK"));
                }

                // * entre número y cadena (repetición — válido, pero informar)
                if (Es(t, "OPERADOR", "*") && i > 0 && i+1 < tokens.Count)
                {
                    string tI = ObtenerTipoReal(tokens[i-1]), tD = ObtenerTipoReal(tokens[i+1]);
                    if ((tI == "Cadena" && (tD == "Entero")) || (tI == "Entero" && tD == "Cadena"))
                        sem.Add(R("Repetición de cadena (*)", tokens[i-1].Lexema + " * " + tokens[i+1].Lexema, "" + t.Linea, "✅ OK (repetición)"));
                    else if (tI == "Cadena" && tD == "Cadena")
                    {
                        sem.Add(R("Tipos incompatibles (*)", tokens[i-1].Lexema + " * " + tokens[i+1].Lexema, "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "No se puede multiplicar Cadena con Cadena",
                            "'*' entre dos cadenas es inválido en Python",
                            "Para repetir: cadena * numero_entero");
                    }
                }

                // División / módulo por cero
                if ((Es(t, "OPERADOR", "/") || Es(t, "OPERADOR", "//") || Es(t, "OPERADOR", "%")) &&
                    i+1 < tokens.Count && tokens[i+1].Lexema == "0")
                {
                    string op = t.Lexema == "/" ? "división" : t.Lexema == "//" ? "división entera" : "módulo";
                    sem.Add(R("División/módulo por cero", t.Lexema + " 0", "" + t.Linea, "❌ Error"));
                    NuevoError("Semántico", t.Linea, t.Columna,
                        "Operación de " + op + " por cero (ZeroDivisionError)",
                        "Dividir o calcular módulo entre 0 causa un error fatal en tiempo de ejecución",
                        "Usa un divisor distinto de 0 o valida: if divisor != 0: resultado = valor " + t.Lexema + " divisor");
                }

                // Comparación con tipos obviamente distintos
                if ((Es(t, "OPERADOR", "==") || Es(t, "OPERADOR", "!=")) && i > 0 && i+1 < tokens.Count)
                {
                    string tI = ObtenerTipoReal(tokens[i-1]), tD = ObtenerTipoReal(tokens[i+1]);
                    if (tI != "?" && tD != "?" && tI != "Variable" && tD != "Variable" && tI != tD)
                    {
                        bool ambosNum = (tI == "Entero" || tI == "Flotante") && (tD == "Entero" || tD == "Flotante");
                        if (!ambosNum)
                        {
                            sem.Add(R("Comparación tipos distintos", tokens[i-1].Lexema + " " + t.Lexema + " " + tokens[i+1].Lexema, "" + t.Linea, "⚠️ Advertencia"));
                            NuevoError("Semántico", t.Linea, t.Columna,
                                "Comparación entre tipos distintos: " + tI + " " + t.Lexema + " " + tD,
                                "Comparar " + tI + " con " + tD + " siempre será " + (t.Lexema == "==" ? "False" : "True"),
                                "Asegúrate que ambos lados sean del mismo tipo antes de comparar");
                        }
                    }
                }

                // return fuera de función
                // Un return está FUERA de función si:
                // 1. No existe ninguna función en símbolos, O
                // 2. La línea donde aparece tiene indentación 0 (nivel global)
                if (Es(t, "RESERVADO", "return"))
                {
                    bool fueraFuncion = !ExisteTipo("Función") || EsLineaNivelGlobal(t.Linea);
                    if (fueraFuncion)
                    {
                        sem.Add(R("return fuera de función", "return", "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "'return' fuera de una función",
                            "'return' solo es válido dentro del cuerpo de una función definida con 'def'",
                            "Coloca el 'return' dentro de una función: def mi_funcion(): ... return valor");
                    }
                }

                // yield fuera de función
                if (Es(t, "RESERVADO", "yield"))
                {
                    bool fueraFuncion = !ExisteTipo("Función") || EsLineaNivelGlobal(t.Linea);
                    if (fueraFuncion)
                    {
                        sem.Add(R("yield fuera de función", "yield", "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "'yield' fuera de una función generadora",
                            "'yield' solo es válido dentro de una función (la convierte en generador)",
                            "Coloca el 'yield' dentro de una función: def generador(): yield valor");
                    }
                }

                // break / continue fuera de bucle
                // Un break/continue está FUERA de bucle si:
                // 1. No existe ningún for/while antes en el código, O
                // 2. La línea tiene indentación 0 (nivel global, fuera de todo bloque)
                if (Es(t, "RESERVADO", "break") || Es(t, "RESERVADO", "continue"))
                {
                    bool hayBucle = HayReservadaAntes(i, "for") || HayReservadaAntes(i, "while");
                    bool fueraBucle = !hayBucle || EsLineaNivelGlobal(t.Linea);
                    if (fueraBucle)
                    {
                        sem.Add(R(t.Lexema + " fuera de bucle", t.Lexema, "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "'" + t.Lexema + "' fuera de un bucle",
                            "'" + t.Lexema + "' solo se puede usar dentro de un bucle 'for' o 'while'",
                            "Coloca '" + t.Lexema + "' dentro de un bloque for o while");
                    }
                    else
                        sem.Add(R(t.Lexema + " dentro de bucle", t.Lexema, "" + t.Linea, "✅ OK"));
                }

                // Llamada a función no definida
                if (t.Tipo == "IDENTIFICADOR" && i+1 < tokens.Count && tokens[i+1].Lexema == "(")
                {
                    bool esBlt  = Reservadas.Contains(t.Lexema);
                    bool esDef  = ExisteNombreConTipo(t.Lexema, "Función");
                    bool esClase= ExisteNombreConTipo(t.Lexema, "Clase");
                    bool esMiem = i > 0 && tokens[i-1].Lexema == ".";
                    bool esBuiltinConst = t.Lexema == "int" || t.Lexema == "str" || t.Lexema == "float" ||
                                         t.Lexema == "bool" || t.Lexema == "list" || t.Lexema == "dict" ||
                                         t.Lexema == "tuple" || t.Lexema == "set" || t.Lexema == "type";

                    if (!esBlt && !esDef && !esClase && !esMiem && !esBuiltinConst)
                    {
                        sem.Add(R("Función no definida", t.Lexema + "()", "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "Función '" + t.Lexema + "' llamada sin haber sido definida",
                            "'" + t.Lexema + "' no está declarada con 'def' ni es un builtin de Python",
                            "Define la función primero: def " + t.Lexema + "(parámetros): ... o verifica el nombre");
                    }
                    else
                        sem.Add(R("Llamada válida", t.Lexema + "()", "" + t.Linea, "✅ OK"));
                }

                // Asignación a palabra reservada
                if (t.Tipo == "IDENTIFICADOR" && Sigue(i, "=") && !Sigue2(i, "="))
                {
                    // Detectar re-asignación de builtins importantes
                    string[] builtinsCriticos = { "list", "dict", "str", "int", "float", "bool",
                                                   "type", "len", "print", "input", "range", "sum",
                                                   "max", "min", "sorted", "open", "True", "False", "None" };
                    foreach (string bc in builtinsCriticos)
                    {
                        if (t.Lexema == bc)
                        {
                            sem.Add(R("Sobreescritura de builtin", t.Lexema + " = ...", "" + t.Linea, "⚠️ Advertencia"));
                            NuevoError("Semántico", t.Linea, t.Columna,
                                "Se está sobreescribiendo el builtin '" + bc + "'",
                                "Asignar un valor a '" + bc + "' oculta la función builtin y puede causar errores difíciles de rastrear",
                                "Cambia el nombre de tu variable para no usar '" + bc + "': usa ej. mi_" + bc);
                            break;
                        }
                    }

                    // Detectar cambio de tipo en reasignación
                    if (i+2 < tokens.Count)
                    {
                        string tipNuevo = TipoDato(tokens[i+2]);
                        foreach (string[] s in simb)
                        {
                            if (s[0] == t.Lexema && s[3] != tipNuevo && s[3] != "?" &&
                                tipNuevo != "?" && s[3] != "Variable" && tipNuevo != "Variable" &&
                                s[3] != "list" && tipNuevo != "list" && s[3] != "dict/set" && tipNuevo != "dict/set")
                            {
                                sem.Add(R("Cambio de tipo", t.Lexema + " era " + s[3] + " → ahora " + tipNuevo, "" + t.Linea, "⚠️ Advertencia"));
                                break;
                            }
                        }
                    }
                }

                // Operadores lógicos sin operandos válidos
                if ((Es(t, "RESERVADO", "and") || Es(t, "RESERVADO", "or")) && i > 0 && i+1 < tokens.Count)
                {
                    bool sinIzq = tokens[i-1].Lexema == "(" || Es(tokens[i-1], "RESERVADO", "and") || Es(tokens[i-1], "RESERVADO", "or");
                    bool sinDer = tokens[i+1].Lexema == ")" || Es(tokens[i+1], "RESERVADO", "and") || Es(tokens[i+1], "RESERVADO", "or");
                    if (sinIzq || sinDer)
                    {
                        sem.Add(R("Operador lógico sin operando", t.Lexema, "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "Operador '" + t.Lexema + "' sin operando " + (sinIzq ? "izquierdo" : "derecho"),
                            "'" + t.Lexema + "' necesita expresiones a ambos lados",
                            "Escríbelo así: condicion1 " + t.Lexema + " condicion2");
                    }
                    else
                        sem.Add(R("Operador lógico", t.Lexema, "" + t.Linea, "✅ OK"));
                }

                // not sin operando
                if (Es(t, "RESERVADO", "not") && i+1 < tokens.Count)
                {
                    bool sinDer = tokens[i+1].Lexema == ")" || tokens[i+1].Lexema == "\n";
                    if (sinDer)
                    {
                        sem.Add(R("'not' sin expresión", "not", "" + t.Linea, "❌ Error"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "'not' sin expresión a la derecha",
                            "'not' necesita una expresión booleana para negar",
                            "Escríbelo así: not condicion o not variable");
                    }
                }

                // is / is not / in / not in — informativo
                if (Es(t, "RESERVADO", "is") && i > 0 && i+1 < tokens.Count)
                    sem.Add(R("Comparación de identidad (is)", tokens[i-1].Lexema + " is ...", "" + t.Linea, "✅ OK"));

                if (Es(t, "RESERVADO", "in") && i > 0 && i+1 < tokens.Count)
                {
                    // Verificar que no sea parte del for
                    bool partFor = i > 1 && Es(tokens[i-2], "RESERVADO", "for");
                    if (!partFor)
                        sem.Add(R("Operador de membresía (in)", tokens[i-1].Lexema + " in ...", "" + t.Linea, "✅ OK"));
                }

                // Cadena en condición booleana sola 
                if (t.Tipo == "CADENA" && i > 0)
                {
                    bool despIf    = Es(tokens[i-1], "RESERVADO", "if")    || Es(tokens[i-1], "RESERVADO", "elif");
                    bool despWhile = Es(tokens[i-1], "RESERVADO", "while");
                    if (despIf || despWhile)
                    {
                        sem.Add(R("Cadena como condición", t.Lexema, "" + t.Linea, "⚠️ Advertencia"));
                        NuevoError("Semántico", t.Linea, t.Columna,
                            "Una cadena de texto usada como condición booleana",
                            "Una cadena no vacía siempre es True en Python — puede ser un error lógico",
                            "¿Quisiste comparar? Usa: variable == " + t.Lexema + " en lugar de solo la cadena");
                    }
                }
            }
        }

        //  VALIDACIÓN DE SÍMBOLOS — errores semánticos sobre la tabla de símbolos
        void ValidarSimbolos()
        {
            // Construir conjunto de nombres que aparecen como argumento
            //    de print(), return, o en expresiones — para evitar falsos positivos
            var nombresUsadosEnExpresion = new HashSet<string>();
            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];
                // Cualquier identificador que aparezca como argumento de llamada
                // o en el lado derecho de una expresión cuenta como "usado"
                if (t.Tipo == "IDENTIFICADOR")
                {
                    // Si viene después de ( , = + - * / % return yield
                    if (i > 0)
                    {
                        string prev = tokens[i-1].Lexema;
                        if (prev == "(" || prev == "," || prev == "+" || prev == "-" ||
                            prev == "*" || prev == "/" || prev == "%" || prev == "==" ||
                            prev == "!=" || prev == "<" || prev == ">" || prev == "<=" ||
                            prev == ">=" || prev == "and" || prev == "or" || prev == "not" ||
                            prev == "return" || prev == "yield" || prev == "print" ||
                            prev == "[" || prev == ":" || prev == "in" )
                            nombresUsadosEnExpresion.Add(t.Lexema);
                    }
                    // Si viene antes de ) , + - * / % ) ] operadores
                    if (i + 1 < tokens.Count)
                    {
                        string next = tokens[i+1].Lexema;
                        if (next == ")" || next == "," || next == "+" || next == "-" ||
                            next == "*" || next == "/" || next == "%" || next == "==" ||
                            next == "!=" || next == "<" || next == ">" || next == "<=" ||
                            next == ">=" || next == "]" || next == "." || next == "[" )
                            nombresUsadosEnExpresion.Add(t.Lexema);
                    }
                    // Si viene después de = (lado derecho de asignación)
                    if (i > 1 && tokens[i-1].Lexema == "=")
                        nombresUsadosEnExpresion.Add(t.Lexema);
                }
            }

            // Variables globales en mayúsculas (convención de constantes Python)
            //    CONSTANTE = valor  →  no se reportan aunque no se usen en scope actual
            //    porque pueden usarse desde otras funciones/clases
            var nombresConstantes = new HashSet<string>();
            foreach (string[] s in simb)
            {
                if (s[1] == "Variable" && s[5] == "Global")
                {
                    // Si todo el nombre es mayúsculas y guiones bajos → es constante
                    bool esConstante = true;
                    foreach (char c in s[0])
                        if (char.IsLower(c)) { esConstante = false; break; }
                    if (esConstante && s[0].Length > 1)
                        nombresConstantes.Add(s[0]);
                }
            }

            // Verificar parámetros nunca usados
            foreach (string[] s in simb)
            {
                if (s[1] != "Parámetro") continue;
                string nom = s[0];
                int lineaDecl = int.TryParse(s[4], out int ld1) ? ld1 : 0;

                // Contar apariciones en tokens en líneas distintas a la declaración
                int usos = 0;
                foreach (Token t in tokens)
                    if (t.Tipo == "IDENTIFICADOR" && t.Lexema == nom && t.Linea != lineaDecl)
                        usos++;

                // También contar si aparece como nombre usado en expresión
                if (nombresUsadosEnExpresion.Contains(nom)) usos++;

                if (usos == 0)
                {
                    sem.Add(R("Parámetro nunca usado", nom + " (en función '" + s[5] + "')", s[4], "⚠️ Advertencia"));
                    NuevoError("Símbolos", lineaDecl, 0,
                        "Parámetro '" + nom + "' declarado pero nunca usado en '" + s[5] + "'",
                        "El parámetro está en la firma de la función pero no se utiliza en su cuerpo",
                        "Usa el parámetro en el cuerpo de la función o elimínalo si no lo necesitas");
                }
            }

            // Verificar variables nunca usadas
            foreach (string[] s in simb)
            {
                if (s[1] != "Variable") continue;
                string nom = s[0];
                int lineaDecl = int.TryParse(s[4], out int ld2) ? ld2 : 0;

                // No reportar constantes globales (MAYUSCULAS)
                if (nombresConstantes.Contains(nom)) continue;

                // Contar cuántas veces aparece en tokens, en líneas distintas a la declaración
                int usos = 0;
                foreach (Token t in tokens)
                    if (t.Tipo == "IDENTIFICADOR" && t.Lexema == nom && t.Linea != lineaDecl)
                        usos++;

                // También contar si aparece en expresiones (lado derecho, argumentos, etc.)
                if (nombresUsadosEnExpresion.Contains(nom)) usos++;

                // Variables en bloques try/except frecuentemente guardan resultados
                // que se usan implícitamente (resultado de operación en try)
                // Las identificamos buscando si la línea de declaración está
                // dentro de un bloque try (hay un 'try' antes en el código)
                bool dentroDeTry = false;
                foreach (Token t in tokens)
                {
                    if (t.Tipo == "IDENTIFICADOR" && t.Lexema == nom && t.Linea == lineaDecl)
                    {
                        // Buscar si hay 'try' en las 10 líneas anteriores
                        foreach (Token t2 in tokens)
                            if (Es(t2, "RESERVADO", "try") && t2.Linea >= lineaDecl - 10 && t2.Linea < lineaDecl)
                            { dentroDeTry = true; break; }
                        break;
                    }
                }
                if (dentroDeTry) continue;

                if (usos == 0)
                {
                    sem.Add(R("Variable declarada pero no usada", nom, s[4], "⚠️ Advertencia"));
                    NuevoError("Símbolos", lineaDecl, 0,
                        "Variable '" + nom + "' declarada en línea " + lineaDecl + " pero nunca usada",
                        "La variable fue asignada pero no se utiliza en ninguna parte del código",
                        "Usa la variable en alguna expresión o elimina la declaración si no la necesitas");
                }
            }
        }

        //  UTILIDADES — funciones auxiliares usadas por todas las fases
        string[] R(params string[] cols) => cols;

        bool Es(Token t, string tipo, string lex) => t.Tipo == tipo && t.Lexema == lex;

        bool Sigue(int i, string lex)  => i + 1 < tokens.Count && tokens[i+1].Lexema == lex;
        bool Sigue2(int i, string lex) => i + 2 < tokens.Count && tokens[i+2].Lexema == lex;

        bool HayEnLinea(int desde, string lex)
        {
            int lin = tokens[desde].Linea;
            for (int j = desde + 1; j < tokens.Count && tokens[j].Linea == lin; j++)
                if (tokens[j].Lexema == lex) return true;
            return false;
        }

        bool HayReservadaAntes(int hasta, string lex)
        {
            for (int j = 0; j < hasta; j++)
                if (Es(tokens[j], "RESERVADO", lex)) return true;
            return false;
        }

        // Devuelve true si la línea indicada empieza en columna 1 (nivel global, sin indentación)
        bool EsLineaNivelGlobal(int lineaNum)
        {
            string[] lineas = rtbCodigo.Text.Split('\n');
            if (lineaNum < 1 || lineaNum > lineas.Length) return true;
            string lin = lineas[lineaNum - 1];
            if (lin.Length == 0) return true;
            return lin[0] != ' ' && lin[0] != '\t';
        }

        // Devuelve true si hay una palabra reservada 'lex' en la MISMA línea, antes de la posición 'hasta'
        bool HayReservadaEnLineaAntes(int hasta, string lex)
        {
            if (hasta == 0) return false;
            int lineaActual = tokens[hasta].Linea;
            for (int j = hasta - 1; j >= 0 && tokens[j].Linea == lineaActual; j--)
                if (Es(tokens[j], "RESERVADO", lex)) return true;
            return false;
        }

        bool ExisteEnSimbolos(string nom)
        {
            foreach (string[] s in simb) if (s[0] == nom) return true;
            return false;
        }

        bool ExisteTipo(string categoria)
        {
            foreach (string[] s in simb) if (s[1] == categoria) return true;
            return false;
        }

        bool ExisteNombreConTipo(string nom, string categoria)
        {
            foreach (string[] s in simb)
            {
                if (s[0] == nom)
                {
                    if (s[1] == categoria) return true;
                    // lambda también es función válida
                    if (categoria == "Función" && s[1] == "Función (lambda)") return true;
                }
            }
            return false;
        }

        void AgregarSimbolo(string nom, string cat, string subcategoria, string tipoDato, string linea, string ambito)
        {
            simb.Add(new string[] { nom, cat, subcategoria, tipoDato, linea, ambito });
        }

        void ActualizarSimbolo(string nom, string nuevoVal, string nuevoTipo)
        {
            for (int k = 0; k < simb.Count; k++)
                if (simb[k][0] == nom)
                {
                    if (nuevoVal != "?")  simb[k][2] = nuevoVal;
                    if (nuevoTipo != "?") simb[k][3] = nuevoTipo;
                    break;
                }
        }

        string TipoDato(Token t)
        {
            if (t.Tipo == "NUMERO_INT")   return "Entero";
            if (t.Tipo == "NUMERO_FLOAT") return "Flotante";
            if (t.Tipo == "CADENA")       return "Cadena";
            if (t.Lexema == "True" || t.Lexema == "False") return "Booleano";
            if (t.Lexema == "None")       return "NoneType";
            if (t.Lexema == "[")          return "list";
            if (t.Lexema == "(")          return "tuple";
            if (t.Lexema == "{")          return "dict/set";
            return "Variable";
        }

        string ObtenerTipoReal(Token t)
        {
            if (t.Tipo == "NUMERO_INT")   return "Entero";
            if (t.Tipo == "NUMERO_FLOAT") return "Flotante";
            if (t.Tipo == "CADENA")       return "Cadena";
            if (t.Lexema == "True" || t.Lexema == "False") return "Booleano";
            if (t.Lexema == "None")       return "NoneType";
            if (t.Tipo == "IDENTIFICADOR")
            {
                foreach (string[] s in simb)
                    if (s[0] == t.Lexema) return s[3];
            }
            return "?";
        }

        void FilaColorEstado(DataGridView dgv, string[] fila, int colEstado)
        {
            int idx = dgv.Rows.Add(fila);
            bool esError = colEstado < fila.Length && fila[colEstado].Contains("❌");
            bool esAdv   = colEstado < fila.Length && fila[colEstado].Contains("⚠️");
            dgv.Rows[idx].DefaultCellStyle.BackColor =
                esError ? Color.FromArgb(255, 220, 220) :
                esAdv   ? Color.FromArgb(255, 255, 200) :
                           Color.FromArgb(220, 255, 220);
        }

        void NuevoError(string fase, int linea, int col, string que, string porque, string como)
        {
            errores.Add(new string[] { fase, "" + linea, "" + (col > 0 ? col.ToString() : "-"), que, porque, como });
        }

        Color ColorToken(string tipo)
        {
            switch (tipo)
            {
                case "RESERVADO":     return Color.FromArgb(0, 0, 200);
                case "IDENTIFICADOR": return Color.Black;
                case "CADENA":        return Color.FromArgb(163, 21, 21);
                case "NUMERO_INT":
                case "NUMERO_FLOAT":  return Color.FromArgb(9, 134, 88);
                case "OPERADOR":      return Color.FromArgb(121, 94, 38);
                case "DELIMITADOR":   return Color.FromArgb(80, 80, 80);
                case "COMENTARIO":    return Color.FromArgb(0, 128, 0);
                case "ERROR":         return Color.Red;
                default:              return Color.Black;
            }
        }
    }

    //  CLASE TOKEN — unidad mínima de análisis
    class Token
    {
        public string Tipo, Lexema;
        public int    Linea, Columna, Indice;

        public Token(string tipo, string lexema, int linea, int columna, int indice)
        {
            Tipo    = tipo;
            Lexema  = lexema;
            Linea   = linea;
            Columna = columna;
            Indice  = indice;
        }
    }
}
