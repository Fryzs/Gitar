using System.Drawing.Drawing2D;
using NAudio.Wave;

namespace Gitar
{
    public partial class Form1 : Form
    {
        /// <summary>
        /// Струна гітари: верхня і нижня точки (у "клітинках" сітки 33×69)
        /// та контрольні точки кривої Безьє, якою струна малюється, коли її смикнули.
        /// </summary>
        private readonly record struct GuitarString(
            PointF Top, PointF Bottom, PointF PluckCtrl1, PointF PluckCtrl2, string SoundFile);

        // Порядок збігається з пунктами меню: F, Si, Sol, Re, La, Mi.
        private static readonly GuitarString[] Strings =
        {
            new(new(25.3f, 9.8f),  new(13.2f, 53), new(21.0f, 24), new(17.0f, 34), "F.mp3"),
            new(new(25.7f, 9.8f),  new(14.0f, 53), new(21.4f, 24), new(17.4f, 34), "Si.mp3"),
            new(new(26.1f, 9.8f),  new(14.7f, 53), new(21.8f, 24), new(17.8f, 34), "Sol.mp3"),
            new(new(26.5f, 9.9f),  new(15.4f, 53), new(22.2f, 24), new(18.2f, 34), "Re.mp3"),
            new(new(26.9f, 9.95f), new(16.2f, 53), new(22.6f, 24), new(18.6f, 34), "La.mp3"),
            new(new(27.3f, 10.2f), new(17.0f, 53), new(23.0f, 24), new(19.0f, 34), "Mi.mp3"),
        };

        private const int MoveStep = 10;
        private const int MinSize = 50;
        private const int MaxSize = 3200;
        private const int PluckFrameMs = 100;
        private const int PluckFrames = 2;

        private readonly Pen _bodyPen = new(Color.Black, 2);
        private readonly Pen _stringPen = new(Color.Black, 1);
        private readonly System.Windows.Forms.Timer _pluckTimer = new() { Interval = PluckFrameMs };

        // Положення і розмір гітари на формі.
        private int x = 10, y = 40, w = 200, h = 200;

        // Анімація: яка струна зараз вигнута (-1 — жодна) і крок анімації.
        private int _pluckedString = -1;
        private int _pluckFrame;

        private WaveOutEvent? _output;
        private AudioFileReader? _reader;

        public Form1()
        {
            InitializeComponent();
            UiTheme.Theme.Apply(this);
            DoubleBuffered = true;
            ResizeRedraw = true;
            _pluckTimer.Tick += PluckTimer_Tick;
            FormClosed += (_, _) =>
            {
                _pluckTimer.Dispose();
                StopSound();
                _bodyPen.Dispose();
                _stringPen.Dispose();
            };
        }

        // Малюємо в OnPaint, а не через CreateGraphics: інакше гітара зникала
        // після згортання вікна чи перекриття іншим вікном.
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGuitar(g);
            DrawStrings(g);
        }

        private void DrawStrings(Graphics g)
        {
            float dx = w / 33.0f;
            float dy = h / 69.0f;
            PointF Map(PointF p) => new(x + dx * p.X, y + dy * p.Y);

            for (int i = 0; i < Strings.Length; i++)
            {
                var s = Strings[i];
                if (i == _pluckedString)
                    g.DrawBezier(_stringPen, Map(s.Top), Map(s.PluckCtrl1), Map(s.PluckCtrl2), Map(s.Bottom));
                else
                    g.DrawLine(_stringPen, Map(s.Top), Map(s.Bottom));
            }
        }

        /// <summary>Корпус, гриф і голова гітари (криві Безьє та лінії).</summary>
        private void DrawGuitar(Graphics g)
        {
            using var highlightPen = new Pen(Color.White, 3);
            float dx = w / 33.0f;
            float dy = h / 69.0f;

            g.DrawLine(_bodyPen, x + dx * 19, y + dy * 69, x + dx * 18, y + dy * 69);
            //1Side
            g.DrawBezier(_bodyPen, x + dx * 18, y + dy * 69, x + dx * 12, y + dy * 68, x + dx * 9.2f, y + dy * 67, x + dx * 7, y + dy * 66);
            g.DrawBezier(_bodyPen, x + dx * 7, y + dy * 66, x + dx * 5, y + dy * 65, x + dx * 3.6f, y + dy * 64, x + dx * 2.9f, y + dy * 63);
            g.DrawBezier(_bodyPen, x + dx * 2.9f, y + dy * 63, x + dx * 2.2f, y + dy * 62, x + dx * 1.9f, y + dy * 61, x + dx * 1.6f, y + dy * 60);
            g.DrawBezier(_bodyPen, x + dx * 1.6f, y + dy * 60, x + dx * 1.3f, y + dy * 59, x + dx * 1.3f, y + dy * 58, x + dx * 1.2f, y + dy * 57);
            g.DrawBezier(_bodyPen, x + dx * 1.2f, y + dy * 57, x + dx * 1.5f, y + dy * 56, x + dx * 1.8f, y + dy * 55, x + dx * 2, y + dy * 54);
            g.DrawBezier(_bodyPen, x + dx * 2, y + dy * 54, x + dx * 2.3f, y + dy * 53, x + dx * 2.9f, y + dy * 52, x + dx * 3.3f, y + dy * 51);
            g.DrawBezier(_bodyPen, x + dx * 3.3f, y + dy * 51, x + dx * 4.1f, y + dy * 50, x + dx * 4.9f, y + dy * 49, x + dx * 5.7f, y + dy * 48);
            g.DrawBezier(_bodyPen, x + dx * 5.7f, y + dy * 48, x + dx * 6.2f, y + dy * 47, x + dx * 7, y + dy * 46, x + dx * 7.3f, y + dy * 45);
            g.DrawBezier(_bodyPen, x + dx * 7.3f, y + dy * 45, x + dx * 8, y + dy * 44, x + dx * 8.2f, y + dy * 43, x + dx * 8.5f, y + dy * 42);
            g.DrawBezier(_bodyPen, x + dx * 8.5f, y + dy * 42, x + dx * 8.7f, y + dy * 41, x + dx * 8.8f, y + dy * 40, x + dx * 8.9f, y + dy * 39);
            g.DrawBezier(_bodyPen, x + dx * 8.9f, y + dy * 39, x + dx * 9, y + dy * 38, x + dx * 9.3f, y + dy * 37, x + dx * 9.7f, y + dy * 36);
            g.DrawBezier(_bodyPen, x + dx * 9.7f, y + dy * 36, x + dx * 10, y + dy * 35, x + dx * 11, y + dy * 34, x + dx * 13, y + dy * 33);

            g.DrawBezier(_bodyPen, x + dx * 13, y + dy * 33, x + dx * 14, y + dy * 32.9f, x + dx * 15, y + dy * 32.8f, x + dx * 16, y + dy * 32.7f);
            g.DrawBezier(_bodyPen, x + dx * 16, y + dy * 32.7f, x + dx * 17, y + dy * 32.8f, x + dx * 17, y + dy * 32.8f, x + dx * 18, y + dy * 33);
            //2Side

            g.DrawBezier(_bodyPen, x + dx * 19, y + dy * 69, x + dx * 23, y + dy * 68, x + dx * 24.1f, y + dy * 67, x + dx * 25.2f, y + dy * 66);
            g.DrawBezier(_bodyPen, x + dx * 25.2f, y + dy * 66, x + dx * 26, y + dy * 65, x + dx * 26.3f, y + dy * 64, x + dx * 26.8f, y + dy * 63);
            g.DrawBezier(_bodyPen, x + dx * 26.8f, y + dy * 63, x + dx * 27, y + dy * 62, x + dx * 27.2f, y + dy * 61, x + dx * 27.3f, y + dy * 60);
            g.DrawBezier(_bodyPen, x + dx * 27.3f, y + dy * 60, x + dx * 27.2f, y + dy * 59, x + dx * 27.2f, y + dy * 58, x + dx * 27.1f, y + dy * 57);
            g.DrawBezier(_bodyPen, x + dx * 27.1f, y + dy * 57, x + dx * 27, y + dy * 56, x + dx * 26.7f, y + dy * 55, x + dx * 26.5f, y + dy * 54);
            g.DrawBezier(_bodyPen, x + dx * 26.5f, y + dy * 54, x + dx * 26.4f, y + dy * 53, x + dx * 26.3f, y + dy * 52, x + dx * 26.2f, y + dy * 51);
            g.DrawBezier(_bodyPen, x + dx * 26.2f, y + dy * 51, x + dx * 26.1f, y + dy * 50, x + dx * 26, y + dy * 49, x + dx * 26, y + dy * 48);
            g.DrawBezier(_bodyPen, x + dx * 26, y + dy * 48, x + dx * 25.9f, y + dy * 47, x + dx * 26.3f, y + dy * 46, x + dx * 26.7f, y + dy * 45);
            g.DrawBezier(_bodyPen, x + dx * 26.7f, y + dy * 45, x + dx * 27.1f, y + dy * 44, x + dx * 27.6f, y + dy * 43, x + dx * 28, y + dy * 42);
            g.DrawBezier(_bodyPen, x + dx * 28, y + dy * 42, x + dx * 28.2f, y + dy * 41, x + dx * 28.5f, y + dy * 40, x + dx * 28.6f, y + dy * 39);
            g.DrawBezier(_bodyPen, x + dx * 28.6f, y + dy * 39, x + dx * 28.3f, y + dy * 38, x + dx * 27.9f, y + dy * 37, x + dx * 27, y + dy * 36);
            g.DrawBezier(_bodyPen, x + dx * 27, y + dy * 36, x + dx * 25, y + dy * 35, x + dx * 23, y + dy * 34, x + dx * 18, y + dy * 33);
            //3D
            g.DrawBezier(_bodyPen, x + dx * (19), y + dy * 69, x + dx * (23 + 1.5f), y + dy * 68, x + dx * (24.1f + 1.5f), y + dy * 67, x + dx * (25.2f + 1.5f), y + dy * 66);
            g.DrawBezier(_bodyPen, x + dx * (25.2f + 1.5f), y + dy * 66, x + dx * (26 + 1.5f), y + dy * 65, x + dx * (26.3f + 1.5f), y + dy * 64, x + dx * (26.8f + 1.5f), y + dy * 63);
            g.DrawBezier(_bodyPen, x + dx * (26.8f + 1.5f), y + dy * 63, x + dx * (27 + 1.5f), y + dy * 62, x + dx * (27.2f + 1.5f), y + dy * 61, x + dx * (27.3f + 1.5f), y + dy * 60);
            g.DrawBezier(_bodyPen, x + dx * (27.3f + 1.5f), y + dy * 60, x + dx * (27.2f + 1.5f), y + dy * 59, x + dx * (27.2f + 1.5f), y + dy * 58, x + dx * (27.1f + 1.5f), y + dy * 57);
            g.DrawBezier(_bodyPen, x + dx * (27.1f + 1.5f), y + dy * 57, x + dx * (27 + 1.5f), y + dy * 56, x + dx * (26.7f + 1.5f), y + dy * 55, x + dx * (26.5f + 1.5f), y + dy * 54);
            g.DrawBezier(_bodyPen, x + dx * (26.5f + 1.5f), y + dy * 54, x + dx * (26.4f + 1.5f), y + dy * 53, x + dx * (26.3f + 1.5f), y + dy * 52, x + dx * (26.2f + 1.5f), y + dy * 51);
            g.DrawBezier(_bodyPen, x + dx * (26.2f + 1.5f), y + dy * 51, x + dx * (26.1f + 1.5f), y + dy * 50, x + dx * (26 + 1.5f), y + dy * 49, x + dx * (26 + 1.5f), y + dy * 48);
            g.DrawBezier(_bodyPen, x + dx * (26 + 1.5f), y + dy * 48, x + dx * (25.9f + 1.5f), y + dy * 47, x + dx * (26.3f + 1.5f), y + dy * 46, x + dx * (26.7f + 1.5f), y + dy * 45);
            g.DrawBezier(_bodyPen, x + dx * (26.7f + 1.5f), y + dy * 45, x + dx * (27.1f + 1.5f), y + dy * 44, x + dx * (27.6f + 1.5f), y + dy * 43, x + dx * (28 + 1.5f), y + dy * 42);
            g.DrawBezier(_bodyPen, x + dx * (28 + 1.5f), y + dy * 42, x + dx * (28.2f + 1.3f), y + dy * 41, x + dx * (28.5f + 1.2f), y + dy * 40, x + dx * (28.6f + 0.8f), y + dy * 39);
            g.DrawBezier(_bodyPen, x + dx * (28.6f + 0.8f), y + dy * 39, x + dx * (28.3f + 0.5f), y + dy * 38, x + dx * (27.9f + 0.3f), y + dy * 37, x + dx * (27), y + dy * 36);
            //Grif
            g.DrawLine(_bodyPen, x + dx * 16.5f, y + dy * 39.4f, x + dx * 25, y + dy * 10);
            g.DrawLine(_bodyPen, x + dx * 20.7f, y + dy * 40.2f, x + dx * 27.7f, y + dy * 10.4f);
            g.DrawBezier(_bodyPen, x + dx * 16.5f, y + dy * 39.4f, x + dx * 18, y + dy * 40.1f, x + dx * 19.5f, y + dy * 40.3f, x + dx * 20.7f, y + dy * 40.2f);
            g.DrawBezier(_bodyPen, x + dx * 25, y + dy * 10, x + dx * 26, y + dy * 9.6f, x + dx * 27, y + dy * 10, x + dx * 27.7f, y + dy * 10.4f);
            //Head
            g.DrawBezier(_bodyPen, x + dx * 25, y + dy * 10, x + dx * 25, y + dy * 8.8f, x + dx * 24.5f, y + dy * 7.5f, x + dx * 25.2f, y + dy * 6);
            g.DrawBezier(_bodyPen, x + dx * 25.2f, y + dy * 6, x + dx * 25.8f, y + dy * 5, x + dx * 26.1f, y + dy * 4, x + dx * 26.4f, y + dy * 3);
            g.DrawBezier(_bodyPen, x + dx * 26.4f, y + dy * 3, x + dx * 26.8f, y + dy * 2, x + dx * 27, y + dy * 1, x + dx * 27.5f, y + dy * 0.3f);
            g.DrawBezier(_bodyPen, x + dx * 27.5f, y + dy * 0.3f, x + dx * 28, y + dy * 0.1f, x + dx * 29, y + dy * 0.1f, x + dx * 30, y + dy * 0.3f);
            g.DrawBezier(_bodyPen, x + dx * 30, y + dy * 0.3f, x + dx * 31, y + dy * 0.5f, x + dx * 32, y + dy * 1, x + dx * 32.6f, y + dy * 1.6f);
            g.DrawBezier(_bodyPen, x + dx * 32.6f, y + dy * 1.6f, x + dx * 32.6f, y + dy * 2, x + dx * 32, y + dy * 3, x + dx * 31.4f, y + dy * 4);
            g.DrawBezier(_bodyPen, x + dx * 31.4f, y + dy * 4, x + dx * 31, y + dy * 5, x + dx * 30.7f, y + dy * 6, x + dx * 30.3f, y + dy * 7);
            g.DrawBezier(_bodyPen, x + dx * 30.3f, y + dy * 7, x + dx * 30.2f, y + dy * 7.5f, x + dx * 30, y + dy * 8, x + dx * 29, y + dy * 9);
            g.DrawBezier(_bodyPen, x + dx * 29, y + dy * 9, x + dx * 28.5f, y + dy * 9.5f, x + dx * 28, y + dy * 10.4f, x + dx * 27.7f, y + dy * 10.4f);

            g.DrawBezier(_bodyPen, x + dx * 27.5f, y + dy * 10.3f, x + dx * 27.7f, y + dy * 9.8f, x + dx * 28, y + dy * 9, x + dx * 29, y + dy * 8);
            g.DrawBezier(_bodyPen, x + dx * 29, y + dy * 8, x + dx * 29.8f, y + dy * 6, x + dx * 31.1f, y + dy * 3, x + dx * 32, y + dy * 1.2f);

            g.DrawBezier(_bodyPen, x + dx * 25.7f, y + dy * 9.9f, x + dx * 26.2f, y + dy * 8, x + dx * 27, y + dy * 6, x + dx * 27.8f, y + dy * 2);
            g.DrawLine(_bodyPen, x + dx * 26.25f, y + dy * 8, x + dx * 26.2f, y + dy * 7);
            g.DrawLine(_bodyPen, x + dx * 26.85f, y + dy * 6, x + dx * 26.7f, y + dy * 4.8f);

            g.DrawBezier(_bodyPen, x + dx * 26.9f, y + dy * 10f, x + dx * 27.3f, y + dy * 8.5f, x + dx * 28.7f, y + dy * 6.3f, x + dx * 30.6f, y + dy * 2.4f);
            g.DrawLine(_bodyPen, x + dx * 27.5f, y + dy * 8.5f, x + dx * 28.5f, y + dy * 7.2f);
            g.DrawLine(_bodyPen, x + dx * 28.6f, y + dy * 6.3f, x + dx * 29.7f, y + dy * 5.1f);

            g.DrawBezier(_bodyPen, x + dx * 27.05f, y + dy * 1.3f, x + dx * 26.4f, y + dy * 0.7f, x + dx * 26, y + dy * 1.9f, x + dx * 26.8f, y + dy * 1.8f);

            using var brush = new SolidBrush(Color.Black);
            using var Left = new GraphicsPath();
            using var Right = new GraphicsPath();
            using var Right1 = new GraphicsPath();
            using var Right2 = new GraphicsPath();

            // Додаємо криву Без'є до шляху
            Left.AddBezier(x + dx * 27.05f, y + dy * 1.3f,
                           x + dx * 26.4f, y + dy * 0.7f,
                           x + dx * 26, y + dy * 1.9f,
                           x + dx * 26.8f, y + dy * 1.8f);
            Left.AddBezier(x + dx * 26.1f, y + dy * 3.9f, x + dx * 25.6f, y + dy * 3.4f, x + dx * 25, y + dy * 4.6f, x + dx * 25.9f, y + dy * 4.5f);
            Left.AddBezier(x + dx * 25.18f, y + dy * 6.2f, x + dx * 24.4f, y + dy * 5.6f, x + dx * 24.1f, y + dy * 6.9f, x + dx * 24.9f, y + dy * 7.1f);
            Right.AddBezier(x + dx * 32.38f, y + dy * 2.3f, x + dx * 32.8f, y + dy * 2.4f, x + dx * 32.3f, y + dy * 3.6f, x + dx * 32f, y + dy * 3f);
            Right1.AddBezier(x + dx * 31f, y + dy * 5f, x + dx * 31.8f, y + dy * 4.9f, x + dx * 31.3f, y + dy * 6.2f, x + dx * 30.7f, y + dy * 5.9f);
            Right2.AddBezier(x + dx * 30.2f, y + dy * 7.3f, x + dx * 30.8f, y + dy * 7.4f, x + dx * 30.3f, y + dy * 8.7f, x + dx * 29.9f, y + dy * 8f);
            // Заповнюємо криву
            g.FillPath(brush, Left);
            g.FillPath(brush, Right);
            g.FillPath(brush, Right1);
            g.FillPath(brush, Right2);



            //Body
            using var Body = new GraphicsPath();

            // Додаємо елементи до шляху
            Body.AddBezier(x + dx * 10, y + dy * 51,
                           x + dx * 14, y + dy * 52.3f,
                           x + dx * 17, y + dy * 53,
                           x + dx * 19.4f, y + dy * 53.6f);

            Body.AddLine(x + dx * 19.4f, y + dy * 53.6f,
                         x + dx * 19.3f, y + dy * 54.9f);

            Body.AddBezier(x + dx * 19.3f, y + dy * 54.9f,
                           x + dx * 17, y + dy * 56f,
                           x + dx * 13, y + dy * 55,
                           x + dx * 10f, y + dy * 52f);

            Body.AddLine(x + dx * 10f, y + dy * 52f,
                         x + dx * 10, y + dy * 51);

            // Заповнюємо фігуру
            g.FillPath(brush, Body);
            g.DrawBezier(highlightPen, x + dx * 12.5f, y + dy * 52.4f, x + dx * 14f, y + dy * 53.2f, x + dx * 16, y + dy * 53.6f, x + dx * 17.5f, y + dy * 53.9f);

            g.FillEllipse(brush, x + dx * 13.7f, y + dy * 42f, dx * 7, dy * 7);
            g.DrawEllipse(_bodyPen, x + dx * 12.7f, y + dy * 41f, dx * 9, dy * 9);
            //Line
            g.DrawLine(_bodyPen, x + dx * 16.8f, y + dy * 38.2f, x + dx * 21f, y + dy * 39f);
            g.DrawLine(_bodyPen, x + dx * 17.3f, y + dy * 36.2f, x + dx * 21.5f, y + dy * 37f);
            g.DrawLine(_bodyPen, x + dx * 17.95f, y + dy * 34.2f, x + dx * 22f, y + dy * 35f);
            g.DrawLine(_bodyPen, x + dx * 18.55f, y + dy * 32.2f, x + dx * 22.4f, y + dy * 33f);
            g.DrawLine(_bodyPen, x + dx * 19.15f, y + dy * 30.2f, x + dx * 22.8f, y + dy * 31f);
            g.DrawLine(_bodyPen, x + dx * 19.75f, y + dy * 28.2f, x + dx * 23.3f, y + dy * 29f);
            g.DrawLine(_bodyPen, x + dx * 20.35f, y + dy * 26.2f, x + dx * 23.8f, y + dy * 27f);
            g.DrawLine(_bodyPen, x + dx * 20.95f, y + dy * 24.2f, x + dx * 24.3f, y + dy * 25f);
            g.DrawLine(_bodyPen, x + dx * 21.50f, y + dy * 22.2f, x + dx * 24.8f, y + dy * 23f);
            g.DrawLine(_bodyPen, x + dx * 22.10f, y + dy * 20.2f, x + dx * 25.3f, y + dy * 21f);
            g.DrawLine(_bodyPen, x + dx * 22.6f, y + dy * 18.2f, x + dx * 25.75f, y + dy * 19f);
            g.DrawLine(_bodyPen, x + dx * 23.25f, y + dy * 16.2f, x + dx * 26.2f, y + dy * 17f);
            g.DrawLine(_bodyPen, x + dx * 23.80f, y + dy * 14.2f, x + dx * 26.7f, y + dy * 15f);
            g.DrawLine(_bodyPen, x + dx * 24.35f, y + dy * 12.2f, x + dx * 27.10f, y + dy * 13f);
        }

        // ═══════════════════════════════════════════════════════════════════════
        //  Переміщення та масштаб
        // ═══════════════════════════════════════════════════════════════════════

        private void upToolStripMenuItem_Click(object sender, EventArgs e) { y -= MoveStep; Invalidate(); }

        private void downToolStripMenuItem_Click(object sender, EventArgs e) { y += MoveStep; Invalidate(); }

        private void leftToolStripMenuItem1_Click(object sender, EventArgs e) { x -= MoveStep; Invalidate(); }

        private void rightToolStripMenuItem_Click(object sender, EventArgs e) { x += MoveStep; Invalidate(); }

        // "+" — збільшити вдвічі (з верхньою межею, щоб не переповнити координати).
        private void toolStripMenuItem2_Click(object sender, EventArgs e) => ScaleGuitar(2.0);

        // "--" — зменшити вдвічі (з нижньою межею: раніше розмір міг дійти до 0).
        private void toolStripMenuItem4_Click(object sender, EventArgs e) => ScaleGuitar(0.5);

        private void ScaleGuitar(double factor)
        {
            w = Math.Clamp((int)(w * factor), MinSize, MaxSize);
            h = Math.Clamp((int)(h * factor), MinSize, MaxSize);
            Invalidate();
        }

        // ═══════════════════════════════════════════════════════════════════════
        //  Ноти: анімація струни + звук
        // ═══════════════════════════════════════════════════════════════════════

        private void fToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(0);

        private void siToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(1);

        private void solToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(2);

        private void reToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(3);

        private void laToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(4);

        private void miToolStripMenuItem_Click(object sender, EventArgs e) => Pluck(5);

        private void Pluck(int stringIndex)
        {
            // Один таймер на всі ноти: раніше кожен клік створював новий таймер,
            // і кілька таймерів зі спільним лічильником ламали анімацію.
            _pluckTimer.Stop();
            _pluckedString = stringIndex;
            _pluckFrame = 0;
            Invalidate();
            _pluckTimer.Start();
            PlaySound(Strings[stringIndex].SoundFile);
        }

        private void PluckTimer_Tick(object? sender, EventArgs e)
        {
            // Струна вигнута PluckFrames кадрів, потім знову пряма.
            if (++_pluckFrame >= PluckFrames)
            {
                _pluckTimer.Stop();
                _pluckedString = -1;
            }
            Invalidate();
        }

        private void PlaySound(string fileName)
        {
            StopSound();
            string path = Path.Combine(AppContext.BaseDirectory, fileName);
            if (!File.Exists(path)) return; // без файлу ноти — лише анімація

            try
            {
                _reader = new AudioFileReader(path);
                _output = new WaveOutEvent();
                _output.Init(_reader);
                _output.Play();
            }
            catch (Exception)
            {
                // Немає аудіопристрою або файл пошкоджений — анімація все одно працює.
                StopSound();
            }
        }

        private void StopSound()
        {
            _output?.Dispose();
            _output = null;
            _reader?.Dispose();
            _reader = null;
        }
    }
}
