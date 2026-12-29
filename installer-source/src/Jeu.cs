// Un jeu pris en charge : sa description vient d'un fichier jeux\*.json. Ajouter un jeu = ajouter un fichier.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace ModsVR
{
    class FichierDuJeu                                                                  // un fichier que le mod pose dans le dossier du jeu
    {
        public string Nom, Marque;                                                      // Marque : texte present dans nos DLL seulement
        public bool CommeLePaquet, Bloque;                                              // CommeLePaquet : a nous s'il est identique au notre ; Bloque : la DLL d'un autre mod empeche l'installation
    }
    class Jeu
    {
        public string Id, Nom, Titre, Titre2, Exe, Processus, Steam, Reglages, Lanceur, EpicAdresse, CheminFichier, CheminCle, CheminSection;
        public bool Ubisoft, Epic, Signatures, CodeDeSortie;
        public Color Accent, Clair;
        public List<string> Connus, Journaux, FichiersDuJoueur, Voisins;
        public List<FichierDuJeu> Poses = new List<FichierDuJeu>();
        public Dictionary<string, object> Fabrication;

        public static List<Jeu> Tous(string dossier)
        {
            var r = new List<Jeu>();
            if (!Directory.Exists(dossier)) return r;
            foreach (string f in Directory.GetFiles(dossier, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                try { r.Add(new Jeu(Outils.LireJson(f))); }
                catch (Exception e) { Outils.Dire("Unreadable description: " + Path.GetFileName(f) + " (" + e.Message + ")"); }
            }
            return r;
        }
        // Descriptions rangees dans le programme lui-meme : un seul fichier a telecharger.
        public static List<Jeu> Integres()
        {
            var r = new List<Jeu>(); Assembly a = Assembly.GetExecutingAssembly();
            foreach (string n in a.GetManifestResourceNames().Where(x => x.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                using (var l = new StreamReader(a.GetManifestResourceStream(n), Encoding.UTF8)) r.Add(new Jeu(new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(l.ReadToEnd())));
            return r;
        }
        Jeu(Dictionary<string, object> d)
        {
            Id = Outils.Champ(d, "id"); Nom = Outils.Champ(d, "nom"); Titre = Outils.Champ(d, "titre"); Titre2 = Outils.Champ(d, "titre2"); Exe = Outils.Champ(d, "exe"); Processus = Path.GetFileNameWithoutExtension(Exe);
            Steam = Outils.Champ(d, "steam"); Ubisoft = Outils.Vrai(d, "ubisoft"); Epic = Outils.Vrai(d, "epic"); Signatures = Outils.Vrai(d, "signatures"); CodeDeSortie = Outils.Vrai(d, "codeDeSortie");
            Reglages = Outils.Champ(d, "reglages"); Lanceur = Outils.Champ(d, "lanceur"); EpicAdresse = Outils.Champ(d, "epicAdresse");
            Accent = Couleur(Outils.Liste(d, "accent")); Clair = Couleur(Outils.Liste(d, "clair"));
            Connus = Outils.Liste(d, "exeConnus").Select(x => x.ToLowerInvariant()).ToList(); Journaux = Outils.Liste(d, "journaux"); Voisins = Outils.Liste(d, "voisins"); FichiersDuJoueur = Outils.Liste(d, "fichiersDuJoueur");
            foreach (var p in Outils.Objets(d, "poses")) Poses.Add(new FichierDuJeu { Nom = Outils.Champ(p, "nom"), Marque = Outils.Champ(p, "marque"), CommeLePaquet = Outils.Vrai(p, "commeLePaquet"), Bloque = Outils.Vrai(p, "bloque") });
            var c = Outils.Objet(d, "cheminDuJeu"); CheminFichier = Outils.Champ(c, "fichier"); CheminSection = Outils.Champ(c, "section"); CheminCle = Outils.Champ(c, "cle");
            Fabrication = Outils.Objet(d, "fabrication");
            if (Id == "" || Exe == "" || Lanceur == "" || Id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new Souci("id, exe, lanceur");
        }
        static Color Couleur(List<string> l) { return l.Count == 3 ? Color.FromArgb(int.Parse(l[0]), int.Parse(l[1]), int.Parse(l[2])) : Color.FromArgb(58, 111, 216); }

        public bool Ouvert { get { Process[] p = Process.GetProcessesByName(Processus); foreach (Process x in p) x.Dispose(); return p.Length > 0; } }
        public void ExigerFerme()
        {
            if (Ouvert) throw new Souci(string.Format("{0} is running. Close it completely, then try again.", Nom));
        }
    }
}
