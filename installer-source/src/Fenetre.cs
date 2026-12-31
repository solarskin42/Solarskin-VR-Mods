// La fenetre : une carte par jeu, l'etat du PC, et ce qui se passe. Couleurs de la fiche Style-UI-MonModVR.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace ModsVR
{
    static class Style
    {
        public static readonly Color Fond = Color.FromArgb(30, 31, 36), Entete = Color.FromArgb(42, 44, 51), Carte = Color.FromArgb(36, 38, 44), Bouton = Color.FromArgb(52, 55, 64), Survol = Color.FromArgb(70, 74, 86), Gris = Color.FromArgb(44, 46, 53),
            Texte = Color.FromArgb(240, 240, 240), Second = Color.FromArgb(158, 163, 173), Discret = Color.FromArgb(110, 114, 124), Alerte = Color.FromArgb(255, 200, 90), Bon = Color.FromArgb(120, 210, 130), Rouge = Color.FromArgb(255, 120, 110);
        public static Font Police(float px, FontStyle s) { return new Font("Segoe UI", px, s, GraphicsUnit.Pixel); }
        public static GraphicsPath Rond(Rectangle r, int d) { var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    }

    // En-tete : le logo (un casque devant le soleil), le nom, un filet dore. Le logo est dessine dans un carre de 256, comme l'icone.
    static class Entete
    {
        public const int Haut = 92;
        static readonly Color Nuit = Color.FromArgb(12, 13, 18), Clair = Color.FromArgb(255, 233, 168), Feu = Color.FromArgb(255, 122, 31);
        static GraphicsPath Casque()
        {
            var p = new GraphicsPath();
            p.AddArc(172, 88, 52, 52, 270, 90); p.AddArc(156, 114, 68, 68, 0, 90); p.AddBezier(166, 182, 152, 182, 148, 174, 142, 165); p.AddArc(111, 157.6f, 34, 34, 325.4f, -110.8f); p.AddBezier(114, 165, 108, 174, 104, 182, 90, 182); p.AddArc(32, 114, 68, 68, 90, 90); p.AddArc(32, 88, 52, 52, 180, 90); p.CloseFigure(); return p;
        }
        static void Disque(Graphics g, float r, params Color[] duBordAuCentre)
        {
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(128 - r, 128 - r, 2 * r, 2 * r); int n = duBordAuCentre.Length;
                using (var b = new PathGradientBrush(p) { InterpolationColors = new ColorBlend { Colors = duBordAuCentre, Positions = Enumerable.Range(0, n).Select(i => i / (n - 1f)).ToArray() } }) g.FillPath(b, p);
            }
        }
        static void Logo(Graphics g, float x, float y, float cote)
        {
            GraphicsState etat = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(cote / 256, cote / 256);
            Disque(g, 132, Color.FromArgb(0, Feu), Color.FromArgb(110, Feu), Color.FromArgb(130, Feu), Color.FromArgb(130, Feu)); Disque(g, 92, Feu, Color.FromArgb(255, 192, 77), Color.FromArgb(255, 220, 130), Color.FromArgb(255, 241, 196));
            g.TranslateTransform(-2.6f, -5.7f); g.ScaleTransform(1.02f, 1.02f);
            using (GraphicsPath p = Casque()) using (var n = new SolidBrush(Nuit)) g.FillPath(n, p);
            using (var s = new Pen(Clair, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var p = new GraphicsPath()) { p.AddLine(66, 100, 190, 100); p.AddArc(174, 100, 32, 28, 270, 80); g.DrawPath(s, p); }
            g.Restore(etat);
        }
        public static void Peindre(Graphics g, int large)
        {
            var tout = new Rectangle(0, 0, large, Haut); Region avant = g.Clip; g.SetClip(tout, CombineMode.Intersect); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var n = new SolidBrush(Nuit)) g.FillRectangle(n, tout);
            Logo(g, 10, 3, 84); using (var t = new LinearGradientBrush(new Rectangle(-1, 0, large + 2, 4), Clair, Color.FromArgb(0, Feu), 0f)) g.FillRectangle(t, 0, Haut - 3, large, 3);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.Default;
            using (Font a = Style.Police(34, FontStyle.Bold), i = Style.Police(34, FontStyle.Bold | FontStyle.Italic), p = Style.Police(14, FontStyle.Regular)) using (var f = new StringFormat(StringFormat.GenericTypographic))
            {
                float w = g.MeasureString("Solarskin", a, 1000, f).Width; const float d = 108;
                g.DrawString("Solarskin", a, Brushes.White, d, 12, f); using (var b = new SolidBrush(Style.Second)) { g.DrawString("VR Mods", i, b, d + w + 12, 12, f); g.DrawString("Free mods, not affiliated with the games' publishers", p, b, d + 2, 60, f); }
            }
            g.Clip = avant;
        }
    }

    class BoutonVr : Button
    {
        public Color Normal = Style.Bouton, Dessus = Style.Survol, Derriere = Color.Empty; bool dessus;
        public BoutonVr() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Font = Style.Police(16, FontStyle.Regular); Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { dessus = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { dessus = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Derriere.IsEmpty ? Parent.BackColor : Derriere); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Style.Rond(r, 12))
            {
                using (var b = new SolidBrush(!Enabled ? Style.Gris : dessus ? Dessus : Normal)) g.FillPath(b, p);
                if (Focused && Enabled && ShowFocusCues) using (var c = new Pen(Style.Texte)) g.DrawPath(c, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Style.Texte : Style.Discret, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    class CarteJeu : Panel
    {
        public readonly Jeu Jeu; public Trouve Ou; public List<Paquet> Paquets = new List<Paquet>(); public Etat Etat; public int Progres = -1; bool? connue; bool occupe, derniereVr; string derniere = ""; string versionDe = "";
        readonly BoutonVr principal = new BoutonVr(), second = new BoutonVr(), avant = new BoutonVr(), retirer = new BoutonVr(), aide = new BoutonVr(), choisir = new BoutonVr(), plat = new BoutonVr(), beta = new BoutonVr(); public Publie Publiee; bool betaPossible; string dite = "";
        readonly Fenetre fenetre; readonly ToolTip bulle = new ToolTip();

        public CarteJeu(Jeu jeu, Fenetre f)
        {
            Jeu = jeu; fenetre = f; Size = new Size(470, 330); BackColor = Style.Carte; DoubleBuffered = true;
            Placer(principal, 24, 186, 292, 52); Placer(plat, 326, 186, 120, 52); plat.Font = Style.Police(16, FontStyle.Bold); principal.Font = Style.Police(20, FontStyle.Bold); principal.Normal = jeu.Accent; principal.Dessus = jeu.Clair;
            Placer(second, 24, 248, 206, 34); Placer(avant, 240, 248, 206, 34); Placer(retirer, 24, 288, 206, 34); Placer(aide, 240, 288, 206, 34); Placer(choisir, 356, 76, 90, 28); choisir.Font = Style.Police(14, FontStyle.Regular); Placer(beta, 356, 22, 90, 28); beta.Font = choisir.Font; beta.Visible = false;
            beta.Click += delegate { if (!Preferences.Betas.Remove(Jeu.Id)) Preferences.Betas.Add(Jeu.Id); Preferences.Garder(); fenetre.Relire(false); };
            principal.Click += delegate { if (Installe) fenetre.Jouer(this); else fenetre.Installer(this); };
            plat.Click += delegate { fenetre.JouerNormal(this); };
            second.Click += delegate { if (MiseAJour) fenetre.Installer(this); else fenetre.Verifier(this); };
            avant.Click += delegate { fenetre.Revenir(this); }; retirer.Click += delegate { fenetre.Desinstaller(this); }; choisir.Click += delegate { fenetre.Choisir(this); };
            aide.Click += delegate { string x = Path.Combine(Installe ? Installation.Dossier(Jeu, Etat.Version) : Paquets.Count > 0 ? Paquets[0].Dossier : "", "README.md"); if (File.Exists(x)) Process.Start("notepad.exe", "\"" + x + "\""); };
        }
        void Placer(Control c, int x, int y, int w, int h) { c.SetBounds(x, y, w, h); Controls.Add(c); }
        public bool Installe { get { return Etat != null && Installation.Installe(Jeu, Etat); } }
        public bool Ailleurs { get { return Publiee != null && (Paquets.Count == 0 || Paquet.Comparer(Publiee.Version, Paquets[0].Version) > 0); } }                    // la plus recente est a telecharger
        public string Neuve { get { return Ailleurs ? Publiee.Version : Paquets.Count > 0 ? Paquets[0].Version : ""; } }
        public bool MiseAJour { get { return Installe && Neuve != "" && (Paquet.Comparer(Neuve, Etat.Version) > 0 || (!Ailleurs && Paquets[0].Version == Etat.Version && Paquets[0].Empreinte != Etat.Empreinte)); } }

        public void Relire(bool chercher)                                               // hors du fil de la fenetre
        {
            if (!Jeu.Ouvert) Installation.Reparer(Jeu); Etat = new Etat(Jeu); Paquets = Paquet.Disponibles(fenetre.DossierPaquets, Jeu); bool voir = Preferences.Mode != "never"; Publiee = voir ? MisesAJour.Mod(Jeu.Id) : null; betaPossible = voir && (Preferences.Betas.Contains(Jeu.Id) || MisesAJour.Beta(Jeu.Id) != null);
            if (Publiee != null && MiseAJour && Ailleurs && dite != Neuve) { dite = Neuve; Outils.Dire(string.Format("{0} {1} is available.{2}", Jeu.Nom, Neuve, Publiee.Nouveautes == "" ? "" : "\n" + Publiee.Nouveautes)); }
            if (chercher || Ou == null || !File.Exists(Ou.Exe))
            {
                if (Etat.Exe != "" && File.Exists(Etat.Exe)) Ou = new Trouve { Exe = Outils.VraiChemin(Etat.Exe), Boutique = Etat.Boutique };
                else { List<Trouve> l = Boutiques.Chercher(Jeu); Ou = l.Count == 1 ? l[0] : l.Count > 1 && Ou != null ? Ou : l.FirstOrDefault(); if (l.Count > 1) Outils.Dire(string.Format("{0}: {1} installs found. Use \"Change\" to pick another one.", Jeu.Nom, l.Count)); }
            }
            derniere = Machine.DernierePartie(Jeu, Etat, out derniereVr);
            if (Ou != null && versionDe != Ou.Exe) { connue = Jeu.Connus.Count == 0 ? (bool?)null : Jeu.Connus.Contains(Outils.Empreinte(Ou.Exe)); versionDe = Ou.Exe; }
        }
        public void Occuper(bool oui) { occupe = oui; if (!oui) Progres = -1; Montrer(); }
        public void Montrer()
        {
            string neuf = Neuve; beta.Visible = betaPossible; beta.Enabled = !occupe; beta.Text = Preferences.Betas.Contains(Jeu.Id) ? "Beta: on" : "Beta: off";
            principal.Text = Installe ? "PLAY IN VR" : neuf == "" ? "Nothing to install yet" : "INSTALL MOD " + neuf;
            principal.Enabled = !occupe && Ou != null && (Installe || neuf != "");
            plat.Text = "PLAY FLAT"; plat.Enabled = !occupe && Ou != null;
            second.Text = MiseAJour ? (neuf == Etat.Version ? "Reinstall " : "Update: ") + neuf : "Check the files";
            second.Normal = MiseAJour ? Jeu.Accent : Style.Bouton; second.Dessus = MiseAJour ? Jeu.Clair : Style.Survol; second.Enabled = !occupe && Installe && Ou != null;
            bool retour = Installe && Etat.Precedente != ""; avant.Text = retour ? "Back to " + Etat.Precedente : "Previous version"; avant.Enabled = !occupe && retour;
            retirer.Text = "Uninstall"; retirer.Enabled = !occupe && Installe; aide.Text = "Read me"; aide.Enabled = Installe || neuf != "";
            choisir.Text = Ou == null ? "Browse…" : "Change…"; choisir.Enabled = !occupe;
            bulle.SetToolTip(plat, "The normal game, on the monitor, without the mod"); bulle.SetToolTip(this, (Ou == null ? "" : Ou.Exe) + (derniere == "" ? "" : "\nLast game: " + derniere)); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var b = new SolidBrush(Jeu.Accent)) g.FillRectangle(b, 0, 0, Width, 4);
            using (Font a = Style.Police(30, FontStyle.Bold), i = Style.Police(30, FontStyle.Bold | FontStyle.Italic), n = Style.Police(16, FontStyle.Regular), p = Style.Police(14, FontStyle.Regular))
            {
                TextRenderer.DrawText(g, Jeu.Titre, a, new Point(18, 18), Style.Texte); int l = TextRenderer.MeasureText(g, Jeu.Titre, a).Width; TextRenderer.DrawText(g, Jeu.Titre2, i, new Point(14 + l, 18), Jeu.Clair);
                Ligne(g, n, 78, "Game", Etat == null ? "Searching..." : Ou == null ? "not found, pick it" : Ou.Boutique, Etat != null && Ou == null ? Style.Alerte : Style.Texte, 250);
                if (Ou != null) TextRenderer.DrawText(g, Ou.Dossier, p, new Rectangle(100, 102, 346, 20), Style.Second, TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix);
                if (Ou != null && connue.HasValue) TextRenderer.DrawText(g, connue.Value ? "known version" : Jeu.Signatures ? "unknown version: the mod will adapt if it can" : "unknown version", p, new Rectangle(100, 122, 346, 20), connue.Value ? Style.Bon : Style.Alerte, TextFormatFlags.Left);
                string neuf = Neuve;
                Ligne(g, n, 146, "Mod", Etat == null ? "" : Installe ? Etat.Version + " installed" + (MiseAJour && neuf != Etat.Version ? "  ·  new version " + neuf : "") : "not installed", Installe ? Style.Bon : Style.Second, 346);
                if (Progres < 0 && Installe && derniere != "") { TextRenderer.DrawText(g, "Last game", p, new Point(20, 166), Style.Second); TextRenderer.DrawText(g, derniere, p, new Rectangle(100, 166, 350, 18), derniereVr ? Style.Bon : Style.Alerte, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); }
            }
            if (Progres >= 0) { using (var r = new SolidBrush(Style.Gris)) g.FillRectangle(r, 24, 174, 422, 5); using (var r = new SolidBrush(Jeu.Clair)) g.FillRectangle(r, 24, 174, 422 * Progres / 100, 5); }
        }
        static void Ligne(Graphics g, Font f, int y, string nom, string valeur, Color c, int large)
        {
            TextRenderer.DrawText(g, nom, f, new Point(20, y), Style.Second); TextRenderer.DrawText(g, valeur, f, new Rectangle(100, y, large, 22), c, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class Fenetre : Form
    {
        public readonly string DossierPaquets; readonly List<CarteJeu> cartes = new List<CarteJeu>(); readonly RichTextBox suivi = new RichTextBox(); readonly Panel etat = new Panel();
        readonly BoutonVr programme = new BoutonVr(), misesAJour = new BoutonVr(), diagnostic = new BoutonVr(), dossier = new BoutonVr(), actualiser = new BoutonVr(), soutien = new BoutonVr(); string runtime = ""; List<string> alertes = new List<string>(); bool occupe, proposee; Publie nouveau;

        public Fenetre(List<Jeu> jeux, string paquets)
        {
            DossierPaquets = paquets; int colonnes = Math.Max(2, Math.Min(Screen.PrimaryScreen.WorkingArea.Width >= 1520 ? 3 : 2, jeux.Count)), rangees = Math.Max(1, (jeux.Count + colonnes - 1) / colonnes);
            Text = "Solarskin VR Mods"; BackColor = Style.Fond; ForeColor = Style.Texte; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            int large = 20 + colonnes * 490, bas = Entete.Haut + 16 + rangees * 350; ClientSize = new Size(large, bas + 296);
            for (int i = 0; i < jeux.Count; ++i) { var c = new CarteJeu(jeux[i], this) { Location = new Point(20 + i % colonnes * 490, Entete.Haut + 16 + i / colonnes * 350) }; cartes.Add(c); Controls.Add(c); }
            etat.SetBounds(20, bas, large - 40, 124); etat.BackColor = Style.Fond; etat.Paint += PeindreEtat; Controls.Add(etat);
            suivi.SetBounds(20, bas + 130, large - 40, 106); suivi.ReadOnly = true; suivi.BorderStyle = BorderStyle.None; suivi.BackColor = Style.Carte; suivi.ForeColor = Style.Second; suivi.Font = Style.Police(14, FontStyle.Regular); suivi.TabStop = false; suivi.DetectUrls = false; Controls.Add(suivi);
            Poser(diagnostic, 20, bas + 248, 170, delegate { Diagnostic(); }); Poser(dossier, 200, bas + 248, 190, delegate { Directory.CreateDirectory(Outils.Racine); Process.Start("explorer.exe", "\"" + Outils.Racine + "\""); });
            Poser(actualiser, 400, bas + 248, 130, delegate { Relire(true); }); Poser(misesAJour, 540, bas + 248, 180, delegate { Preferences.Mode = Preferences.Mode == "ask" ? "auto" : Preferences.Mode == "auto" ? "never" : "ask"; Preferences.Garder(); Textes(); Relire(false); });
            Poser(soutien, 730, bas + 248, 170, delegate { Process.Start(new ProcessStartInfo(Soutien) { UseShellExecute = true }); }); soutien.Normal = Color.FromArgb(190, 92, 20); soutien.Dessus = Color.FromArgb(230, 122, 36);
            Poser(programme, large - 270, bas, 250, delegate { if (nouveau != null) MettreAJourProgramme(); }); programme.BringToFront(); programme.Visible = false; programme.Normal = Color.FromArgb(58, 111, 216); programme.Dessus = Color.FromArgb(76, 141, 255);
            Outils.Afficher = Ecrire; Textes(); Load += delegate { Relire(true); };
            Activated += delegate { if (occupe) return; string r = Machine.Runtime(); if (r != runtime) { runtime = r; etat.Invalidate(); } };              // Virtual Desktop ne change le runtime qu'a la connexion du casque
            FormClosing += (o, e) => { if (occupe && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Ecrire("Wait for the current operation to finish."); } };
        }
        const string Soutien = "https://ko-fi.com/solarskin42";
        void Poser(BoutonVr b, int x, int y, int w, EventHandler clic) { b.SetBounds(x, y, w, 34); b.Click += clic; Controls.Add(b); }
        void Textes()
        {
            misesAJour.Text = "Updates: " + (Preferences.Mode == "auto" ? "automatic" : Preferences.Mode == "never" ? "never" : "ask me"); diagnostic.Text = "Create diagnostic"; dossier.Text = "Mods folder"; actualiser.Text = "Refresh"; soutien.Text = "Support my work";
            foreach (CarteJeu c in cartes) c.Montrer(); etat.Invalidate(); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Entete.Peindre(g, ClientSize.Width);
            using (Font p = Style.Police(14, FontStyle.Regular))
            {
                TextRenderer.DrawText(g, "v" + Outils.Version, p, new Rectangle(ClientSize.Width - 90, ClientSize.Height - 38, 70, 24), Style.Discret, TextFormatFlags.Right);
            }
        }
        void PeindreEtat(object o, PaintEventArgs e)
        {
            using (Font n = Style.Police(15, FontStyle.Regular))
            {
                TextRenderer.DrawText(e.Graphics, "OpenXR runtime:", n, new Point(0, 0), Style.Second); int l = TextRenderer.MeasureText(e.Graphics, "OpenXR runtime:", n).Width;
                TextRenderer.DrawText(e.Graphics, runtime == "" ? "none" : runtime, n, new Point(l, 0), runtime == "" ? Style.Alerte : Style.Bon);
                // Touches communes aux mods, avec tous les casques (le bouton menu, lui, change selon le jeu et le runtime).
                int large = etat.Width / 3;
                string[] quoi = { "Recenter the view", "VR menu", "Game menu" }, comment = { "Press both sticks briefly, or Home", "Hold both sticks 1 second, or Insert", "Left stick pressed + A" };
                using (Font p = Style.Police(13, FontStyle.Regular)) for (int i = 0; i < 3; ++i) { TextRenderer.DrawText(e.Graphics, quoi[i], p, new Rectangle(i * large, 36, large - 8, 18), Style.Second, TextFormatFlags.Left | TextFormatFlags.EndEllipsis); TextRenderer.DrawText(e.Graphics, comment[i], n, new Rectangle(i * large, 53, large - 8, 22), Style.Texte, TextFormatFlags.Left | TextFormatFlags.EndEllipsis); }
                int y = 82; foreach (string a in alertes.Take(2)) { TextRenderer.DrawText(e.Graphics, a, n, new Rectangle(0, y, etat.Width, 20), Style.Alerte, TextFormatFlags.EndEllipsis); y += 20; }
            }
        }
        void Ecrire(string t)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(Ecrire), t); } catch (InvalidOperationException) { } return; }
            suivi.AppendText((suivi.TextLength > 0 ? "\n" : "") + t); suivi.SelectionStart = suivi.TextLength; suivi.ScrollToCaret();
        }

        // Une seule operation a la fois, hors du fil de la fenetre.
        void Faire(CarteJeu carte, Action<Action<int>> travail, string reussite) { Faire(carte, travail, reussite, null); }
        void Faire(CarteJeu carte, Action<Action<int>> travail, string reussite, Action ensuite)
        {
            if (occupe) return; occupe = true; foreach (CarteJeu c in cartes) c.Occuper(true);
            var fil = new Thread(delegate()
            {
                string souci = null;
                try { travail(x => BeginInvoke(new Action(() => { if (carte != null) { carte.Progres = x; carte.Invalidate(new Rectangle(24, 174, 422, 6)); } }))); foreach (CarteJeu c in cartes) c.Relire(false); }
                catch (Souci e) { souci = e.Message; Outils.Noter("ISSUE " + e.Message); }
                catch (Exception e) { souci = "Unexpected problem: " + e.Message; Outils.Noter(e.ToString()); try { foreach (CarteJeu c in cartes) c.Relire(false); } catch (Exception) { } }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        occupe = false; foreach (CarteJeu c in cartes) c.Occuper(false);
                        if (souci != null) { Ecrire(souci); MessageBox.Show(this, souci, "Solarskin VR Mods", MessageBoxButtons.OK, MessageBoxIcon.Warning); } else if (reussite != null) Ecrire(reussite);
                        if (souci == null && ensuite != null) ensuite();
                    }));
                }
                catch (InvalidOperationException) { }
            }) { IsBackground = true }; fil.SetApartmentState(ApartmentState.STA); fil.Start();
        }
        public void Relire(bool chercher) { Faire(null, p => { if (chercher) MisesAJour.Oublier(); if (MisesAJour.Possible && !MisesAJour.Interroger(600, 8000)) Outils.Dire("Could not check for updates (offline?). Installed mods can still be played."); foreach (CarteJeu c in cartes) c.Relire(chercher); string r = Machine.Runtime(); List<string> a = Machine.Alertes(); Publie n = Preferences.Mode == "never" ? null : MisesAJour.Installateur(); if (chercher) Voisins();
                BeginInvoke(new Action(() => { runtime = r; alertes = a; etat.Invalidate(); nouveau = n; programme.Visible = n != null; if (n != null) programme.Text = "Update Solarskin VR Mods to " + n.Version; })); }, null, delegate { if (nouveau != null && !proposee) { proposee = true; if (Preferences.Mode == "auto" || Demander("Solarskin VR Mods " + nouveau.Version + " is available (you have " + Outils.Version + ").", nouveau, "Update now? Solarskin VR Mods will restart.", MessageBoxButtons.YesNo) == DialogResult.Yes) MettreAJourProgramme(); } }); }
        void Voisins()
        {
            List<string> l = Machine.Couches(); if (l.Count > 0) Outils.Dire(string.Join(", ", l) + " is installed for all OpenXR games. If a mod shows a black screen or runs badly, turn it off first.");
            foreach (CarteJeu c in cartes) if (c.Ou != null) { string n = string.Join(", ", c.Jeu.Voisins.Where(x => File.Exists(Path.Combine(c.Ou.Dossier, x)))); if (n != "") Outils.Dire(string.Format("{0}: {1} is in the game folder. Another mod (ReShade, another VR mod...) may conflict.", c.Jeu.Nom, n)); }
        }
        DialogResult Demander(string titre, Publie p, string question, MessageBoxButtons boutons)
        {
            string n = p == null ? "" : p.Nouveautes; if (n.Length > 1200) n = n.Substring(0, 1200) + "..."; return MessageBox.Show(this, titre + (n == "" ? "" : "\n\n" + n) + "\n\n" + question, "Solarskin VR Mods", boutons, MessageBoxIcon.Question);
        }
        void MettreAJourProgramme()
        {
            Publie p = nouveau; string exe = Application.ExecutablePath; bool fini = false;
            Faire(cartes.FirstOrDefault(), x => { MisesAJour.Installer(p, exe, x); fini = true; }, null, delegate
            {
                if (!fini) return;
                try { Process.Start(new ProcessStartInfo(exe, "--updated") { UseShellExecute = false }); Close(); }
                catch (Exception e) { Outils.Noter(e.ToString()); MisesAJour.Remettre(exe); MessageBox.Show(this, "The new version did not start. The current version was put back.", "Solarskin VR Mods"); }
            });
        }
        // Prend la version la plus recente : a cote du programme, ou en ligne.
        static void Poser(CarteJeu c, Action<int> p)
        {
            if (!c.Ailleurs) { Installation.Installer(c.Jeu, c.Paquets[0], c.Ou, p); return; }
            c.Jeu.ExigerFerme(); try { Paquet q = MisesAJour.Mod(c.Jeu, c.Publiee, x => p(x / 2)); Installation.Installer(c.Jeu, q, c.Ou, x => p(50 + x / 2)); } finally { MisesAJour.Nettoyer(); }
        }
        public void Installer(CarteJeu c)
        {
            string autre = Installation.AutreMod(c.Jeu, c.Ou.Dossier, false);
            if (autre != "" && !c.Jeu.Poses.First(x => x.Nom == autre).Bloque) Ecrire(string.Format("{0} from another mod is in the game folder: it will not be replaced, and both mods may conflict.", autre));
            if (Machine.SmartAppControl && MessageBox.Show(this, "Smart App Control is on in Windows. It blocks unsigned files, so this mod will probably not start.\n\nInstall anyway?", "Solarskin VR Mods", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Faire(c, p => Poser(c, p), string.Format("Never started {0} on this PC? Press PLAY FLAT first, go to the main menu, then quit. After that, press PLAY IN VR.", c.Jeu.Nom));
        }
        // Avant chaque partie : le mod est-il a jour ? Sans reponse d'Internet, la version installee est lancee.
        public void Jouer(CarteJeu c)
        {
            Faire(c, p =>
            {
                c.Jeu.ExigerFerme(); if (MisesAJour.Possible && !MisesAJour.Interroger(300, 5000)) Outils.Dire("Could not check for updates (offline?). Starting the installed version."); c.Relire(false);
                if (c.MiseAJour && Preferences.Mode != "never" && Paquet.Comparer(c.Neuve, c.Etat.Version) > 0)
                {
                    var r = DialogResult.Yes; if (Preferences.Mode == "ask") Invoke(new Action(() => r = Demander(string.Format("{0} mod {1} is available (you have {2}).", c.Jeu.Nom, c.Neuve, c.Etat.Version), c.Ailleurs ? c.Publiee : null, "Update before playing? Your settings are kept.", MessageBoxButtons.YesNoCancel)));
                    if (r == DialogResult.Cancel) return;
                    if (r == DialogResult.Yes) try { Poser(c, p); c.Relire(false); } catch (Exception e) { Outils.Noter(e.ToString()); Outils.Dire(e.Message); c.Relire(false); Outils.Dire("Starting the installed version."); }
                }
                Outils.Dire(string.Format("Starting {0} in VR (mod {1}). The headset must be connected to the PC.", c.Jeu.Nom, c.Etat.Version)); Partie.Jouer(c.Jeu);
            }, null);
        }
        public void JouerNormal(CarteJeu c) { Faire(c, p => { Outils.Dire(string.Format("Starting {0} on the monitor, without the mod.", c.Jeu.Nom)); Partie.JouerNormal(c.Jeu, c.Ou.Exe); }, null); }
        public void Revenir(CarteJeu c) { Faire(c, p => Installation.Revenir(c.Jeu), null); }
        public void Verifier(CarteJeu c)
        {
            Faire(c, p => { var l = Installation.Verifier(c.Jeu, p); if (l.Count > 0) throw new Souci("Missing or modified files: " + string.Join(", ", l.Take(8)) + "\r\nUninstall then reinstall the mod: your settings are kept."); }, c.Jeu.Nom + ": all mod files are fine.");
        }
        public void Desinstaller(CarteJeu c)
        {
            if (MessageBox.Show(this, string.Format("Remove the VR mod from {0}?\r\nThe game goes back to normal. Your VR settings are kept.", c.Jeu.Nom), "Solarskin VR Mods", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Faire(c, p => Installation.Desinstaller(c.Jeu), null);
        }
        public void Choisir(CarteJeu c)
        {
            using (var d = new OpenFileDialog { Filter = c.Jeu.Exe + "|" + c.Jeu.Exe, Title = string.Format("Where is {0}?", c.Jeu.Exe) })
            {
                if (c.Ou != null) d.InitialDirectory = c.Ou.Dossier; if (d.ShowDialog(this) != DialogResult.OK) return;
                if (c.Etat != null && c.Etat.Version != "" && !Outils.MemeChemin(d.FileName, c.Etat.Exe)) { MessageBox.Show(this, "Uninstall the mod first: it is set up in the other game folder.", "Solarskin VR Mods"); return; }
                c.Ou = new Trouve { Exe = Outils.VraiChemin(d.FileName), Boutique = d.FileName.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0 ? "Steam" : "chosen by you" }; Faire(null, p => { }, null);
            }
        }
        void Diagnostic()
        {
            Faire(null, p => { string z = Machine.Diagnostic(cartes.Select(x => x.Jeu).ToList(), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); Outils.Dire("Diagnostic created on the Desktop, without your name: " + Path.GetFileName(z)); }, null);
        }
        public void Image(string fichier) { using (var b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(fichier); } }
    }
}
