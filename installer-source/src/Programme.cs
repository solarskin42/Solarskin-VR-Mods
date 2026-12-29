using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Solarskin VR Mods")]
[assembly: System.Reflection.AssemblyProduct("Solarskin VR Mods")]
[assembly: System.Reflection.AssemblyCompany("Solarskin")]
[assembly: System.Reflection.AssemblyDescription("Installs, updates, launches and removes free VR mods. https://github.com/solarskin42/Solarskin-VR-Mods")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 Solarskin")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]

namespace ModsVR
{
    static class Programme
    {
        [STAThread]
        static int Main(string[] a)
        {
            var jeux = Jeu.Integres();
            if (a.Length == 1 && a[0] == "--check") return jeux.Count > 0 ? MisesAJour.CodeEssai : 1;          // une nouvelle version est essayee ainsi avant de remplacer celle-ci
            if (a.Length == 3 && a[0] == "--retirer")                                   // relance par nous-memes avec les droits d'administrateur
            {
                Jeu j = jeux.FirstOrDefault(x => x.Id == a[1]); if (j == null || !Directory.Exists(a[2])) return 2; Outils.Racine = a[2]; var e = new Etat(j);
                return e.Exe != "" && Path.GetFileName(e.Exe).Equals(j.Exe, StringComparison.OrdinalIgnoreCase) && Installation.RetirerDuJeu(j, e, Path.GetDirectoryName(e.Exe)) ? 0 : 1;
            }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Preferences.Lire(); bool premier; using (var unSeul = new Mutex(true, "Mods_VR_installateur", out premier))
            {
                if (!premier && a.Length == 1 && a[0] == "--updated") try { premier = unSeul.WaitOne(15000); } catch (AbandonedMutexException) { premier = true; }      // l'ancienne version se ferme
                if (!premier) { MessageBox.Show("Solarskin VR Mods is already open.", "Solarskin VR Mods"); return 1; }
                Application.Run(new Fenetre(jeux, Path.Combine(Outils.DossierProgramme, "packages")));
            }
            return 0;
        }
    }
}
