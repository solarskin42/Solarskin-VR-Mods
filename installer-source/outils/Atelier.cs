// Atelier (pas distribue) : fabrique les paquets et essaie l'installateur.
//   Atelier paquets <dossier Mods_VR> <sortie>   Atelier essais   Atelier detection <sortie>   Atelier image <sortie> <fichier.png>   Atelier partie <sortie> <jeu> <runtime OpenXR .json>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace ModsVR
{
    static class Atelier
    {
        [STAThread]
        static int Main(string[] a)
        {
            Outils.Afficher = Console.WriteLine;
            try
            {
                if (a[0] == "paquets") { Paquets(a[1], a[2]); return 0; }
                if (a[0] == "essais") return Essais();
                if (a[0] == "publication") { Publication(a[1], a[2], a.Length > 3 ? a[3] : ""); return 0; }
                if (a[0] == "remplacement") return Remplacement(a[1]);
                if (a[0] == "detection") return Detection(a[1]);
                if (a[0] == "image") return Image(a[1], a[2]);
                if (a[0] == "plat") return Plat(a[1]); if (a[0] == "partie") return UnePartie(a[1], a[2], a[3], a.Length > 4 ? a[4] : "", a.Length > 5 ? int.Parse(a[5]) : 20);
            }
            catch (Exception e) { Console.WriteLine("ECHEC : " + e); return 1; }
            return 2;
        }

        static void Paquets(string mods, string sortie)
        {
            string ici = Path.Combine(mods, "Installateur_VR", "jeux");
            foreach (string f in Directory.GetFiles(ici, "*.json"))
            {
                Jeu j = Jeu.Tous(ici).First(x => x.Id == Outils.Champ(Outils.LireJson(f), "id")); var fab = j.Fabrication; string source = Chemin(mods, Outils.Champ(fab, "source"));
                Match v = Regex.Match(File.ReadLines(Chemin(mods, Outils.Champ(fab, "version")), Encoding.UTF8).First(), @"(?<!\d)\d+\.\d+(\.\d+)*(-beta\d+)?"); if (!v.Success) throw new Souci("version introuvable : " + j.Nom);
                string dossier = Path.Combine(sortie, "packages", j.Id, v.Value); if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
                foreach (string n in Outils.Liste(fab, "fichiers")) Outils.Copier(Chemin(source, n), Chemin(dossier, n));
                foreach (string d in Outils.Liste(fab, "dossiers")) foreach (string x in Directory.GetFiles(Chemin(source, d), "*", SearchOption.AllDirectories)) Outils.Copier(x, Path.Combine(dossier, x.Substring(source.Length + 1)));
                foreach (string x in Outils.Liste(fab, "ajouts")) { string[] p = x.Split(new[] { "=>" }, StringSplitOptions.None); Outils.Copier(Chemin(mods, p[0]), Chemin(dossier, p.Length > 1 ? p[1] : p[0].Split('\\').Last())); }
                Outils.Copier(Chemin(mods, Outils.Champ(fab, "modeleReglages")), Path.Combine(dossier, j.Reglages));
                var liste = new List<object>(); long total = 0;
                foreach (string x in Directory.GetFiles(dossier, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    string n = x.Substring(dossier.Length + 1).Replace('/', '\\'), petit = n.ToLowerInvariant(); long t = new FileInfo(x).Length; total += t;
                    if (petit.EndsWith(".pdb") || petit.EndsWith(".bin") || petit.EndsWith(".log") || petit == j.Exe.ToLowerInvariant()) throw new Souci("fichier interdit dans un paquet : " + n);
                    liste.Add(new Dictionary<string, object> { { "name", n }, { "size", t }, { "sha256", Outils.Empreinte(x) } });
                }
                Outils.EcrireJson(Path.Combine(dossier, Paquet.Manifeste), new Dictionary<string, object> { { "game", j.Id }, { "version", v.Value }, { "files", liste } });
                string texte = File.ReadAllText(f, Encoding.UTF8); int k = texte.IndexOf("\"fabrication\""); k = texte.LastIndexOf(',', k); string public_ = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "integres", Path.GetFileName(f)); Directory.CreateDirectory(Path.GetDirectoryName(public_)); File.WriteAllText(public_, texte.Substring(0, k) + "\r\n}\r\n", new UTF8Encoding(false));
                Console.WriteLine("{0} {1} : {2} fichiers, {3:0.0} Mo", j.Nom, v.Value, liste.Count, total / 1e6);
            }
        }
        // Prepare ce qui sera mis en ligne : programme, archives des mods marques « publier », liste. adresse = releases du depot (vide : fichiers a cote de la liste).
        // Une release par fichier et par version : « mudrunner-0.9 », « installer-0.3 ».
        static void Publication(string sortie, string notes, string adresse)
        {
            string p = Path.Combine(sortie, "publication"); if (Directory.Exists(p)) Directory.Delete(p, true); Directory.CreateDirectory(p); var mods = new Dictionary<string, object>();
            string exe = Path.Combine(p, "Solarskin_VR.exe"); Outils.Copier(Path.Combine(sortie, "Solarskin_VR.exe"), exe);
            foreach (string d in Directory.GetDirectories(Path.Combine(sortie, "packages")).Where(x => Outils.Champ(Outils.Objet(Outils.LireJson(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jeux", Path.GetFileName(x) + ".json")), "fabrication"), "publier") == "True"))
            {
                Paquet q = Directory.GetDirectories(d).Select(Paquet.Lire).Where(x => x != null).OrderByDescending(x => x.Version, Comparer<string>.Create(Paquet.Comparer)).First(); string zip = Path.Combine(p, q.Jeu + "-" + q.Version + ".zip");
                using (var z = new ZipArchive(new FileStream(zip, FileMode.Create), ZipArchiveMode.Create)) foreach (string x in Directory.GetFiles(q.Dossier, "*", SearchOption.AllDirectories)) using (Stream o = z.CreateEntry(x.Substring(q.Dossier.Length + 1).Replace('\\', '/'), CompressionLevel.Optimal).Open()) using (var s = File.OpenRead(x)) s.CopyTo(o);
                mods[q.Jeu] = Fiche(q.Version, zip, adresse == "" ? "" : adresse + q.Jeu + "-" + q.Version + "/", Path.Combine(notes, q.Jeu + "-" + q.Version + ".txt"));
            }
            Outils.EcrireJson(Path.Combine(p, MisesAJour.NomListe), new Dictionary<string, object> { { "schema", 1 }, { "installer", Fiche(Outils.Version, exe, adresse == "" ? "" : adresse + "installer-" + Outils.Version + "/", Path.Combine(notes, "installer-" + Outils.Version + ".txt")) }, { "mods", mods } });
            Console.WriteLine("Publication prete : " + string.Join(", ", Directory.GetFiles(p).Select(x => Path.GetFileName(x) + " " + (new FileInfo(x).Length / 1e6).ToString("0.0") + " Mo")));
        }
        static Dictionary<string, object> Fiche(string version, string fichier, string adresse, string notes)
        {
            return new Dictionary<string, object> { { "version", version }, { "url", adresse + Path.GetFileName(fichier) }, { "sha256", Outils.Empreinte(fichier) }, { "size", new FileInfo(fichier).Length }, { "notes", File.Exists(notes) ? File.ReadAllText(notes, Encoding.UTF8).Trim() : "" } };
        }
        static string Chemin(string a, string b) { return Path.Combine(a, b.Replace('\\', Path.DirectorySeparatorChar)); }

        // ---- essais, dans un dossier temporaire et avec de faux jeux
        static int bons, mauvais;
        static void Voir(string quoi, bool ok) { if (ok) ++bons; else ++mauvais; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + quoi); }
        static bool Refuse(Action a, string contient) { try { a(); } catch (Souci e) { return e.Message.IndexOf(contient, StringComparison.OrdinalIgnoreCase) >= 0; } return false; }
        static void Ecrit(string f, string t) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, t, Outils.Octets); }
        static Paquet FauxPaquet(string racine, Jeu j, string version, string ini, Dictionary<string, string> fichiers)
        {
            string d = Path.Combine(racine, j.Id, version); if (Directory.Exists(d)) Directory.Delete(d, true);
            foreach (var f in fichiers) Ecrit(Path.Combine(d, f.Key.Replace('\\', Path.DirectorySeparatorChar)), f.Value); Ecrit(Path.Combine(d, j.Reglages), ini); Ecrit(Path.Combine(d, j.Lanceur), "# " + version);
            Outils.EcrireJson(Path.Combine(d, Paquet.Manifeste), new Dictionary<string, object> { { "game", j.Id }, { "version", version }, { "files", Directory.GetFiles(d, "*", SearchOption.AllDirectories).Select(x => (object)new Dictionary<string, object> { { "name", x.Substring(d.Length + 1).Replace('/', '\\') }, { "size", new FileInfo(x).Length }, { "sha256", Outils.Empreinte(x) } }).ToList() } });
            return Paquet.Lire(d);
        }
        static int Essais()
        {
            string t = Path.Combine(Path.GetTempPath(), "essais Mods-VR é " + Process.GetCurrentProcess().Id), jeuS = Path.Combine(t, "jeux", "Steep"), jeuM = Path.Combine(t, "jeux", "MudRunner"), paquets = Path.Combine(t, "paquets"), ici = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jeux");
            Outils.Racine = Path.Combine(t, "racine"); Outils.Afficher = delegate { }; Action<int> rien = delegate { };
            List<Jeu> jeux = Jeu.Tous(ici); Jeu s = jeux.First(x => x.Id == "steep"), m = jeux.First(x => x.Id == "mudrunner"); s.Processus = m.Processus = "aucun-jeu-de-ce-nom"; m.FichiersDuJoueur.Clear(); m.FichiersDuJoueur.Add(Path.Combine(t, "local", "MudRunnerVR", "lancement.ini"));
            Ecrit(Path.Combine(jeuS, "Steep.exe"), "jeu"); Ecrit(Path.Combine(jeuM, "MudRunner.exe"), "jeu"); Ecrit(Path.Combine(jeuS, "nvngx_dlss.dll"), "DLSS du joueur");
            var fs = new Dictionary<string, string> { { "hid.dll", "x MonModVR-HidProxy- 1" }, { "nvngx_dlss.dll", "DLSS du mod" }, { "licenses\\a.txt", "licence" } }; var fm = new Dictionary<string, string> { { "d3d9.dll", "x MudRunner VR 0.8 : x" } };
            var ouS = new Trouve { Exe = Path.Combine(jeuS, "Steep.exe"), Boutique = "Steam" }; var ouM = new Trouve { Exe = Path.Combine(jeuM, "MudRunner.exe"), Boutique = "Epic Games" };
            string depart = Photo(jeuS);

            Console.WriteLine("Versions"); string[] ordre = { "0.9", "0.10", "0.10.1", "1.0-beta1", "1.0-beta2", "1.0-beta10", "1.0", "1.0.1", "1.1" };
            Voir("ordre des versions", Enumerable.Range(0, ordre.Length - 1).All(i => Paquet.Comparer(ordre[i], ordre[i + 1]) < 0 && Paquet.Comparer(ordre[i + 1], ordre[i]) > 0) && Paquet.Comparer("1.0", "1.0") == 0);

            Console.WriteLine("Jeu normal, sans le mod");
            Voir("chemin ecrit comme sur le disque", Outils.VraiChemin(ouS.Exe.ToLowerInvariant()) == Outils.VraiChemin(ouS.Exe) && Path.GetFileName(Outils.VraiChemin(ouS.Exe.ToLowerInvariant())) == "Steep.exe");
            Voir("adresses de lancement", Boutiques.Adresse(s, "D:\\x\\steamapps\\common\\Steep\\Steep.exe") == "steam://rungameid/460920" && Boutiques.Adresse(m, ouM.Exe).StartsWith("com.epicgames.launcher://apps/") && Boutiques.Adresse(m, "D:\\steamapps\\common\\MudRunner\\MudRunner.exe") == "steam://rungameid/675010" && Boutiques.Adresse(s, ouS.Exe) == ouS.Exe);

            Console.WriteLine("Premiere installation");
            Paquet p13 = FauxPaquet(paquets, s, "0.13", "; note \u00e9\r\n[VR]\r\nA=1\r\nB=2\r\nC=3\r\nGameExe=\r\n[Autre]\r\nA=9\r\n", fs); Installation.Installer(s, p13, ouS, rien); var e = new Etat(s); string d13 = Installation.Dossier(s, "0.13"), ini = Path.Combine(d13, "SteepVR.ini");
            Voir("version notee, lanceur en place", e.Version == "0.13" && Installation.Installe(s, e)); Voir("sous-dossier copie", File.Exists(Path.Combine(d13, "licenses", "a.txt"))); Voir("chemin du jeu ecrit une fois, dans [VR]", Regex.Matches(File.ReadAllText(ini, Outils.Octets), "GameExe=").Count == 1 && File.ReadAllText(ini, Encoding.Default).Contains("GameExe=" + ouS.Exe));
            Voir("fichiers verifies", Installation.Verifier(s, rien).Count == 0); Voir("dossier du jeu pas touche a l'installation", Photo(jeuS) == depart); Voir("DLSS du joueur sauvegarde", e.Sauvegardes.Count == 1 && File.ReadAllText((string)e.Sauvegardes["nvngx_dlss.dll"]) == "DLSS du joueur");

            Console.WriteLine("Mise a jour");
            File.WriteAllText(ini, File.ReadAllText(ini, Outils.Octets).Replace("B=2", "B=22\r\nAjout=7"), Outils.Octets);                                  // le joueur change B
            Paquet p14 = FauxPaquet(paquets, s, "0.14", "[VR]\r\nA=100\r\nB=200\r\nD=4\r\nGameExe=\r\n[Autre]\r\nA=9\r\n", fs); Installation.Installer(s, p14, ouS, rien); e = new Etat(s); string i14 = File.ReadAllText(Path.Combine(Installation.Dossier(s, "0.14"), "SteepVR.ini"), Outils.Octets);
            Voir("reglage change par le joueur garde", i14.Contains("B=22\r\n")); Voir("reglage jamais change : nouvelle valeur", i14.Contains("A=100")); Voir("reglage ajoute par le mod garde", i14.Contains("Ajout=7")); Voir("reglage nouveau ajoute, ancien retire", i14.Contains("D=4") && !i14.Contains("C=3")); Voir("version precedente gardee", e.Version == "0.14" && e.Precedente == "0.13" && Directory.Exists(d13));
            Installation.Revenir(s); e = new Etat(s); Voir("retour a la 0.13", e.Version == "0.13" && e.Precedente == "0.14"); Installation.Revenir(s);
            Paquet p15 = FauxPaquet(paquets, s, "0.15", "[VR]\r\nA=100\r\nB=200\r\nGameExe=\r\n", fs); Installation.Installer(s, p15, ouS, rien); Voir("deux versions gardees au plus", !Directory.Exists(d13) && Directory.Exists(Installation.Dossier(s, "0.14")));
            Installation.Installer(s, p15, ouS, rien); e = new Etat(s); Voir("reinstallation de la meme version", e.Version == "0.15" && e.Precedente == "0.14" && File.ReadAllText(Path.Combine(Installation.Dossier(s, "0.15"), "SteepVR.ini")).Contains("B=22"));
            Voir("paquets tries, le plus recent d'abord", Paquet.Disponibles(paquets, s).Select(x => x.Version).SequenceEqual(new[] { "0.15", "0.14", "0.13" }));

            Console.WriteLine("Protections");
            string f15 = Path.Combine(Installation.Dossier(s, "0.15"), "hid.dll"); File.AppendAllText(f15, "!"); Voir("fichier modifie reconnu", Installation.Verifier(s, rien).SequenceEqual(new[] { "hid.dll" }));
            File.AppendAllText(Path.Combine(p14.Dossier, "hid.dll"), "!"); Voir("paquet modifie refuse", Refuse(() => Installation.Installer(s, p14, ouS, rien), "incomplete") && new Etat(s).Version == "0.15");
            Voir("chemin qui sort du dossier refuse", Refuse(() => Outils.Dedans(t, "..\\x.dll"), "refused"));
            Ecrit(Path.Combine(jeuM, "d3d9.dll"), "un autre mod"); Paquet pm = FauxPaquet(paquets, m, "0.8", "[MudRunnerVR]\r\nTAA=0\r\n", fm); Voir("DLL d'un autre mod : refus, rien d'installe", Refuse(() => Installation.Installer(m, pm, ouM, rien), "another mod") && new Etat(m).Version == ""); File.Delete(Path.Combine(jeuM, "d3d9.dll"));
            m.Processus = Process.GetCurrentProcess().ProcessName; Voir("jeu ouvert : refus", Refuse(() => Installation.Installer(m, pm, ouM, rien), "is running")); m.Processus = "aucun-jeu-de-ce-nom";

            Console.WriteLine("Desinstallation");
            foreach (string n in new[] { "hid.dll", "nvngx_dlss.dll" }) File.Copy(Path.Combine(Installation.Dossier(s, "0.14"), n), Path.Combine(jeuS, n), true); Ecrit(Path.Combine(jeuS, "SteepVR-load.txt"), "x");             // ce que fait le lanceur du mod
            Installation.Desinstaller(s); Voir("dossier du jeu exactement comme avant", Photo(jeuS) == depart); Voir("dossier du mod retire", !Directory.Exists(Path.Combine(Outils.Racine, "steep")));
            Installation.Installer(s, p15, ouS, rien); Voir("reinstallation : reglages retrouves", File.ReadAllText(Path.Combine(Installation.Dossier(s, "0.15"), "SteepVR.ini")).Contains("B=22"));
            Ecrit(Path.Combine(jeuS, "hid.dll"), "un autre mod"); Installation.Desinstaller(s); Voir("DLL d'un autre mod laissee en place", File.ReadAllText(Path.Combine(jeuS, "hid.dll")) == "un autre mod");
            Installation.Installer(m, pm, ouM, rien); Voir("MudRunner : jeu.txt", File.ReadAllText(Path.Combine(Installation.Dossier(m, "0.8"), "jeu.txt")) == jeuM); File.Copy(Path.Combine(Installation.Dossier(m, "0.8"), "d3d9.dll"), Path.Combine(jeuM, "d3d9.dll")); Ecrit(m.FichiersDuJoueur[0], "x");
            Directory.Delete(jeuM, true); Installation.Desinstaller(m); Voir("jeu disparu : desinstallation possible", !Directory.Exists(Path.Combine(Outils.Racine, "mudrunner")) && !File.Exists(m.FichiersDuJoueur[0]));

            Console.WriteLine("Panne en pleine installation");
            Installation.Installer(s, p13, ouS, rien); Paquet pp = FauxPaquet(paquets, s, "0.16", "[VR]\r\nA=1\r\n", fs); string avantPanne = Photo(Path.Combine(Outils.Racine, "steep")); Installation.Panne = delegate { throw new IOException("panne"); };
            bool rate = false; try { Installation.Installer(s, pp, ouS, rien); } catch (IOException) { rate = true; } Voir("autre version : tout remis comme avant", rate && Photo(Path.Combine(Outils.Racine, "steep")) == avantPanne);
            rate = false; try { Installation.Installer(s, p13, ouS, rien); } catch (IOException) { rate = true; } Voir("meme version : tout remis comme avant", rate && Installation.Installe(s, new Etat(s)) && Installation.Verifier(s, rien).Count == 0); Installation.Panne = null;
            Directory.Move(Installation.Dossier(s, "0.13"), Installation.Dossier(s, "0.13") + ".old"); Directory.CreateDirectory(Installation.Dossier(s, "0.16") + ".new"); Installation.Reparer(s); Voir("PC coupe pendant l'installation : repare", Installation.Installe(s, new Etat(s)) && !Directory.Exists(Installation.Dossier(s, "0.16") + ".new")); Installation.Desinstaller(s);

            Console.WriteLine("Dossier du mod tenu par un autre programme (Epic, Steam)");
            Installation.Installer(s, p13, ouS, rien);
            using (Process tient = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "ping.exe"), "-n 60 127.0.0.1") { WorkingDirectory = Installation.Dossier(s, "0.13"), UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
            {
                Installation.Desinstaller(s); Voir("desinstallation : plus aucun fichier", Directory.Exists(Installation.Dossier(s, "0.13")) && Directory.GetFiles(Path.Combine(Outils.Racine, "steep"), "*", SearchOption.AllDirectories).Length == 0);
                Installation.Installer(s, p13, ouS, rien); Voir("reinstallation possible", Installation.Installe(s, new Etat(s)) && Installation.Verifier(s, rien).Count == 0);
                tient.Kill(); tient.WaitForExit();
            }
            Installation.Desinstaller(s); Voir("dossier libere : tout est retire", !Directory.Exists(Path.Combine(Outils.Racine, "steep")));

            Console.WriteLine("Mises a jour");
            string ligne = Path.Combine(t, "ligne"), exe = Path.Combine(t, "prog", "Solarskin_VR.exe"), secours = MisesAJour.Ancien(exe); Outils.DossierProgramme = Path.Combine(t, "prog"); Ecrit(exe, "programme 1"); Ecrit(Path.Combine(ligne, "neuf.exe"), "programme 2");
            Paquet e1 = FauxPaquet(Path.Combine(t, "sources"), s, "0.20", "[VR]\r\nA=1\r\n", fs), e2 = FauxPaquet(Path.Combine(t, "sources"), s, "0.21-beta1", "[VR]\r\nA=1\r\n", fs); ZipFile.CreateFromDirectory(e1.Dossier, Path.Combine(ligne, "s20.zip")); ZipFile.CreateFromDirectory(e2.Dossier, Path.Combine(ligne, "s21.zip"));
            Action<Action<Dictionary<string, object>, Dictionary<string, object>>> lister = delegate(Action<Dictionary<string, object>, Dictionary<string, object>> change)
            {
                var stable = Fiche("0.20", Path.Combine(ligne, "s20.zip"), "", ""); var prog = Fiche("9.0", Path.Combine(ligne, "neuf.exe"), "", ""); stable["beta"] = Fiche("0.21-beta1", Path.Combine(ligne, "s21.zip"), "", ""); if (change != null) change(stable, prog);
                Outils.EcrireJson(Path.Combine(ligne, MisesAJour.NomListe), new Dictionary<string, object> { { "schema", 1 }, { "installer", prog }, { "mods", new Dictionary<string, object> { { "steep", stable } } } }); MisesAJour.Oublier();
            };
            Ecrit(Path.Combine(t, "prog", "updates.txt"), ""); Voir("sans adresse : rien n'est demande", !MisesAJour.Possible && !MisesAJour.Interroger(0, 2000)); Ecrit(Path.Combine(t, "prog", "updates.txt"), Path.Combine("..", "ligne")); lister(null);
            // Les deux facons : dossier du PC, puis serveur web local.
            int port = 18000 + Process.GetCurrentProcess().Id % 20000; var serveur = new HttpListener(); serveur.Prefixes.Add("http://localhost:" + port + "/"); serveur.Start();
            var filServeur = new Thread(delegate() { try { while (true) { var c = serveur.GetContext(); string f = Path.Combine(ligne, Path.GetFileName(c.Request.Url.LocalPath)); if (File.Exists(f)) { byte[] b = File.ReadAllBytes(f); c.Response.ContentLength64 = b.Length; c.Response.OutputStream.Write(b, 0, b.Length); } else c.Response.StatusCode = 404; c.Response.Close(); } } catch (Exception) { } }) { IsBackground = true }; filServeur.Start();
            foreach (string mode in new[] { "dossier", "web" })
            {
                if (mode == "web") Ecrit(Path.Combine(t, "prog", "updates.txt"), "http://localhost:" + port + "/" + MisesAJour.NomListe); lister(null); Preferences.Betas.Clear();
                Voir(mode + " : liste lue, versions trouvees", MisesAJour.Interroger(0, 5000) && MisesAJour.Installateur().Version == "9.0" && MisesAJour.Mod("steep").Version == "0.20" && MisesAJour.Mod("mudrunner") == null);
                Preferences.Betas.Add("steep"); Voir(mode + " : beta seulement si demandee", MisesAJour.Mod("steep").Version == "0.21-beta1"); Preferences.Betas.Clear();
                Paquet q = MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien); Installation.Installer(s, q, ouS, rien); MisesAJour.Nettoyer(); Voir(mode + " : mod telecharge puis installe", new Etat(s).Version == "0.20" && Installation.Verifier(s, rien).Count == 0 && !Directory.Exists(MisesAJour.Telechargements)); Installation.Desinstaller(s);
                lister((x, y) => x["sha256"] = new string('0', 64)); MisesAJour.Interroger(0, 5000); Voir(mode + " : fichier abime refuse", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "damaged"));
                lister((x, y) => x["size"] = 10); MisesAJour.Interroger(0, 5000); Voir(mode + " : fichier trop gros refuse", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "larger"));
                lister((x, y) => x["url"] = "absent.zip"); MisesAJour.Interroger(0, 5000); Voir(mode + " : fichier absent, rien ne change", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "Nothing was changed"));
            }
            lister((x, y) => x["url"] = "http://example.com/s20.zip"); MisesAJour.Interroger(0, 5000); Voir("adresse sans protection refusee", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "Unsafe"));
            lister((x, y) => x["minInstaller"] = "5.0"); MisesAJour.Interroger(0, 5000); Voir("mod qui demande un installateur plus recent", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "Update Solarskin VR Mods first"));
            lister((x, y) => { var f = Fiche("0.22", Path.Combine(ligne, "s20.zip"), "", ""); foreach (var k in f) x[k.Key] = k.Value; }); MisesAJour.Interroger(0, 5000); Voir("archive d'une autre version refusee", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "not the announced"));
            string mechant = Path.Combine(ligne, "mal.zip"); using (var zm = new ZipArchive(new FileStream(mechant, FileMode.Create), ZipArchiveMode.Create)) using (var wm = new StreamWriter(zm.CreateEntry("../../dehors.txt").Open())) wm.Write("x"); lister((x, y) => { foreach (var k in Fiche("0.20", mechant, "", "")) x[k.Key] = k.Value; }); MisesAJour.Interroger(0, 5000); Voir("archive qui sort de son dossier refusee", Refuse(() => MisesAJour.Mod(s, MisesAJour.Mod("steep"), rien), "refused"));
            lister(null); MisesAJour.Interroger(0, 5000); Voir("programme neuf qui ne demarre pas : l'ancien reste", Refuse(() => MisesAJour.Installer(MisesAJour.Installateur(), exe, rien), "does not start") && File.ReadAllText(exe) == "programme 1");
            MisesAJour.Remplacer(Path.Combine(ligne, "neuf.exe"), exe); Voir("programme remplace, ancien garde", File.ReadAllText(exe) == "programme 2" && File.ReadAllText(secours) == "programme 1"); MisesAJour.Remettre(exe); Voir("ancien programme remis", File.ReadAllText(exe) == "programme 1");
            serveur.Stop(); var w2 = Stopwatch.StartNew(); Voir("sans Internet : la liste connue reste, sans attendre", !MisesAJour.Interroger(0, 3000) && w2.ElapsedMilliseconds < 8000 && MisesAJour.Mod("steep") != null);
            Preferences.Mode = "auto"; Preferences.Betas.Add("steep"); Preferences.Garder(); Preferences.Mode = "ask"; Preferences.Betas.Clear(); Preferences.Lire(); Voir("preferences gardees", Preferences.Mode == "auto" && Preferences.Betas.Contains("steep")); Preferences.Mode = "ask"; Preferences.Betas.Clear();

            Console.WriteLine("Derniere partie");
            Installation.Installer(s, p15, ouS, rien); string dl = Installation.Dossier(s, "0.15"); bool enVr; Voir("jamais joue : rien", Machine.DernierePartie(s, new Etat(s), out enVr) == "");
            Ecrit(Path.Combine(dl, "SteepVR-host.log"), "a\nRESULT: VR started | Quest 3 | VDXR | 10x10\nb\n"); Voir("VR reussie", Machine.DernierePartie(s, new Etat(s), out enVr).StartsWith("VR started (Quest 3)") && enVr);
            File.SetLastWriteTime(Path.Combine(dl, "SteepVR-host.log"), DateTime.Now.AddMinutes(-5)); Machine.NoterEchec(s, "No headset.\r\nConnect it."); Voir("restee a plat : la cause", Machine.DernierePartie(s, new Etat(s), out enVr).StartsWith("not in VR: No headset. Connect it.") && !enVr);
            Ecrit(Path.Combine(dl, "SteepVR-host.log"), "RESULT: on the screen | refused\n"); File.SetLastWriteTime(Path.Combine(dl, "SteepVR-host.log"), DateTime.Now.AddMinutes(5)); Voir("la plus recente gagne", Machine.DernierePartie(s, new Etat(s), out enVr).StartsWith("not in VR: refused")); Installation.Desinstaller(s);
            Voir("desinstallation : note retiree", !Directory.Exists(Path.Combine(Outils.Racine, "steep")));

            Console.WriteLine("Diagnostic");
            Installation.Installer(s, p15, ouS, rien); string moi = "C:\\Users\\" + Environment.UserName + "\\x " + Environment.UserName + " " + Environment.MachineName; Ecrit(Path.Combine(Installation.Dossier(s, "0.15"), "SteepVR-native.log"), moi); string z = Machine.Diagnostic(jeux, t);
            using (var a = System.IO.Compression.ZipFile.OpenRead(z)) { string tout = string.Join("\n", a.Entries.Select(x => { using (var r = new StreamReader(x.Open(), Outils.Octets)) return r.ReadToEnd(); })); Voir("rapport et journaux", a.Entries.Count >= 3); foreach (Match q in Regex.Matches(tout, "(?i).{0,40}(users.{1,3}" + Regex.Escape(Environment.UserName) + "|\\b" + Regex.Escape(Environment.MachineName) + "\\b).{0,20}")) Console.WriteLine("    " + q.Value); Voir("sans nom d'utilisateur ni de PC", !Regex.IsMatch(tout, "(?i)users\\\\" + Regex.Escape(Environment.UserName)) && (Environment.MachineName.Length < 3 || !Regex.IsMatch(tout, "(?i)\\b" + Regex.Escape(Environment.MachineName) + "\\b"))); }
            Directory.Delete(t, true); Console.WriteLine("{0} reussis, {1} echecs", bons, mauvais); return mauvais == 0 ? 0 : 1;
        }
        static string Photo(string d) { return string.Join("|", Directory.GetFiles(d, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).Select(x => x + ":" + Outils.Empreinte(x))); }

        // Mise a jour du vrai programme, pendant qu'il est ouvert.
        static int Remplacement(string sortie)
        {
            string t = Path.Combine(Path.GetTempPath(), "Mods-VR essai " + Process.GetCurrentProcess().Id), exe = Path.Combine(t, "Solarskin_VR.exe"), neuf = Path.Combine(t, "ligne", "Solarskin_VR.exe"); Outils.Racine = Path.Combine(t, "racine"); Outils.DossierProgramme = t;
            Outils.Copier(Path.Combine(sortie, "Solarskin_VR.exe"), exe); Outils.Copier(exe, neuf); File.AppendAllText(neuf, "x"); Ecrit(Path.Combine(t, "updates.txt"), "ligne");
            var fiche = Fiche("9.0", neuf, "", ""); Outils.EcrireJson(Path.Combine(t, "ligne", MisesAJour.NomListe), new Dictionary<string, object> { { "schema", 1 }, { "installer", fiche }, { "mods", new Dictionary<string, object>() } });
            using (Process p = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false }))
            {
                Thread.Sleep(4000); Voir("programme ouvert", !p.HasExited); MisesAJour.Interroger(0, 5000); MisesAJour.Installer(MisesAJour.Installateur(), exe, delegate { });
                Voir("programme remplace pendant qu'il est ouvert", Outils.Empreinte(exe) == Outils.Empreinte(neuf) && File.Exists(MisesAJour.Ancien(exe))); p.Kill(); p.WaitForExit();
            }
            Thread.Sleep(500); Directory.Delete(t, true); return mauvais == 0 ? 0 : 1;
        }

        static int Detection(string sortie)
        {
            Console.WriteLine(Machine.Windows() + " | " + Machine.Processeur()); foreach (string c in Machine.Cartes()) Console.WriteLine("  " + c);
            Console.WriteLine("Runtime : " + Machine.Runtime() + " | Smart App Control : " + Machine.SmartAppControl + " | Visual C++ : " + Machine.VisualCpp);
            foreach (Jeu j in Jeu.Tous(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "integres"))) { var w = Stopwatch.StartNew(); foreach (Trouve x in Boutiques.Chercher(j)) Console.WriteLine("{0} : {1} | {2} | {3} | {4} ms", j.Nom, x.Boutique, x.Exe, j.Connus.Contains(Outils.Empreinte(x.Exe)) ? "connue" : "INCONNUE", w.ElapsedMilliseconds); foreach (Paquet p in Paquet.Disponibles(Path.Combine(sortie, "packages"), j)) Console.WriteLine("  paquet {0} : {1} abimes", p.Version, Paquet.Abimes(p.Dossier, p.Fichiers, null, null).Count); }
            return 0;
        }
        static int Image(string sortie, string fichier)
        {
            Application.EnableVisualStyles();
            var f = new Fenetre(Jeu.Tous(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "integres")), Path.Combine(sortie, "packages")); var m = new System.Windows.Forms.Timer { Interval = 6000 }; m.Tick += delegate { m.Stop(); f.Image(fichier); f.Close(); }; f.Shown += delegate { m.Start(); }; Application.Run(f); return 0;
        }
        // Bouton PLAY FLAT : la boutique lance le jeu, le mod reste eteint.
        static int Plat(string id)
        {
            Jeu j = Jeu.Tous(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "integres")).First(x => x.Id == id); Trouve ou = Boutiques.Chercher(j).First(); Console.WriteLine(Boutiques.Adresse(j, ou.Exe));
            Partie.JouerNormal(j, ou.Exe);
            for (int i = 0; i < 90 && !j.Ouvert; ++i) Thread.Sleep(1000); bool lance = j.Ouvert; Thread.Sleep(20000); Console.WriteLine(lance ? "LANCE" : "PAS LANCE");
            foreach (Process p in Process.GetProcessesByName(j.Processus)) try { Console.WriteLine("Modules du mod : " + string.Join(", ", p.Modules.Cast<ProcessModule>().Select(x => x.ModuleName).Where(x => x.StartsWith("SteepVR", StringComparison.OrdinalIgnoreCase) || x.StartsWith("openxr", StringComparison.OrdinalIgnoreCase)))); } catch (Exception e) { Console.WriteLine("Modules : " + e.Message); }
            Fermer(j);
            return lance ? 0 : 1;
        }
        // Vraie partie au simulateur : installe, lance, laisse tourner, ferme le jeu, desinstalle.
        // Reglages d'essai : "Cle=Valeur" avant le lancement, "@20 Cle=Valeur" 20 secondes apres, "essai.txt=wait 5000|lose" : commandes de MudRunner.
        static void Regler(Jeu j, string dossier, string r)
        {
            int k = r.IndexOf('='); string cle = r.Substring(0, k), v = r.Substring(k + 1); if (cle == "essai.txt") { File.WriteAllText(Path.Combine(dossier, cle), v.Replace("|", "\r\n")); return; }
            string f = Path.Combine(dossier, j.Reglages), x = File.ReadAllText(f, Outils.Octets), motif = "(?m)^" + Regex.Escape(cle) + "=[^\r\n]*"; Console.WriteLine("reglage " + r);
            File.WriteAllText(f, Regex.IsMatch(x, motif) ? Regex.Replace(x, motif, cle + "=" + v) : new Regex(@"(?m)^\[[^\]]+\]").Replace(x, m => m.Value + "\r\n" + cle + "=" + v, 1), Outils.Octets);
        }
        static int UnePartie(string sortie, string id, string simulateur, string reglages, int duree)
        {
            Outils.Racine = Path.Combine(Path.GetTempPath(), "Mods_VR_essai"); Jeu j = Jeu.Tous(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "integres")).First(x => x.Id == id); Trouve ou = Boutiques.Chercher(j).First(); string dossierJeu = ou.Dossier;
            if (new Etat(j).Version != "") { Console.WriteLine("Reste d'un essai precedent : retire."); Fermer(j); Installation.Desinstaller(j); }
            string avant = PhotoPoses(j, dossierJeu); Installation.Installer(j, Paquet.Disponibles(Path.Combine(sortie, "packages"), j)[0], ou, delegate { });
            int code = 0; try { Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", simulateur); foreach (string r in reglages.Split(';')) if (r != "" && r[0] != '@') Regler(j, Installation.Dossier(j, new Etat(j).Version), r);
                Partie.Jouer(j); Console.WriteLine("LANCEMENT REUSSI"); for (int s = 0; s < duree && j.Ouvert; ++s) { foreach (string r in reglages.Split(';')) if (r.StartsWith("@" + s + " ")) Regler(j, Installation.Dossier(j, new Etat(j).Version), r.Substring(r.IndexOf(' ') + 1)); Thread.Sleep(1000); }
                if (!j.Ouvert) { Console.WriteLine("LE JEU S'EST FERME TOUT SEUL"); code = 1; } bool enVr; Console.WriteLine("Derniere partie : " + Machine.DernierePartie(j, new Etat(j), out enVr)); } catch (Exception e) { Console.WriteLine("LANCEMENT RATE : " + e.Message); code = 1; Thread.Sleep(15000); Console.WriteLine(j.Ouvert ? "Le jeu tourne toujours." : "LE JEU S'EST FERME TOUT SEUL"); }
            foreach (string n in j.Journaux) { string x = Path.Combine(Installation.Dossier(j, new Etat(j).Version), n); if (File.Exists(x)) File.Copy(x, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "essai-" + id + "-" + n), true); }
            foreach (string c in new[] { "captures", "SteepVR-captures" }) { string x = Path.Combine(Installation.Dossier(j, new Etat(j).Version), c), la = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "captures-" + id); if (Directory.Exists(x)) { Directory.CreateDirectory(la); foreach (string b in Directory.GetFiles(x)) File.Copy(b, Path.Combine(la, Path.GetFileName(b)), true); } }
            Fermer(j);                    // le mod remet les reglages du jeu
            Installation.Desinstaller(j); Console.WriteLine("Fichiers du mod avant : " + avant + "\r\nFichiers du mod apres : " + PhotoPoses(j, dossierJeu)); return code;
        }
        // Ferme la partie d'essai que l'atelier a lui-meme lancee. MudRunner demande une confirmation : on l'arrete alors.
        static void Fermer(Jeu j)
        {
            for (int i = 0; i < 6 && j.Ouvert; ++i) { foreach (Process p in Process.GetProcessesByName(j.Processus)) p.CloseMainWindow(); Thread.Sleep(5000); }
            if (j.Ouvert) { Console.WriteLine("Le jeu demande une confirmation : partie d'essai arretee."); foreach (Process p in Process.GetProcessesByName(j.Processus)) p.Kill(); } Thread.Sleep(12000);
        }
        static string PhotoPoses(Jeu j, string d) { return string.Join(", ", j.Poses.Where(f => File.Exists(Path.Combine(d, f.Nom))).Select(f => f.Nom)); }
    }
}
