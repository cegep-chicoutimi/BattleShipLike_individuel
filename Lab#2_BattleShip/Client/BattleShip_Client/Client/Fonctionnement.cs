using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleShip;

namespace Client
{
    internal class Fonctionnement
    {
        CommunicationClient communicationClient = new CommunicationClient();
        De_Serialisation deSe = new De_Serialisation();
        private string adresseServeur;
        GrilleBattle maGrille;
        GrilleBattle grilleAttaque;
        bool reponse;
        bool rejouer = true;
        bool gagner;
        bool demanderRejouer;
        string error;

        public void Sequence()
        {
            // === CONNEXION AU SERVEUR ===
            Console.WriteLine("\nVeuillez entrer l'adresse du serveur s'il vous plait : ");
            adresseServeur = Console.ReadLine() ?? string.Empty;

            reponse = communicationClient.StartClient(adresseServeur);
            if (!reponse)
            {
                Console.WriteLine("Connexion au serveur impossible.");
                return;
            }

            // === BOUCLE PRINCIPALE ===
            while (rejouer)
            {
                // Initialisation des grilles
                Console.WriteLine("Entrez la taille de la grille :");
                int lignes, colonnes;
                do
                {
                    Console.Write("Nombre de lignes (entre 4 et 12) : ");
                } while (!int.TryParse(Console.ReadLine(), out lignes) || lignes < 4 || lignes > 12);

                do
                {
                    Console.Write("Nombre de colonnes (entre 4 et 12) : ");
                } while (!int.TryParse(Console.ReadLine(), out colonnes) || colonnes < 4 || colonnes > 12);

                communicationClient.EnvoisMessage(deSe.Serialize($"{lignes},{colonnes}"));
                Console.Clear();
                maGrille = new GrilleBattle(lignes, colonnes);
                grilleAttaque = new GrilleBattle(lignes, colonnes);

                gagner = false;

                // Placement des bateaux
                Console.WriteLine("Placez vos bateaux (ex: A1 B1 pour un bateau horizontal) :");
                string coord = Console.ReadLine();
                while (!maGrille.PlacerBateau(coord, out error))
                {
                    Console.WriteLine($"{error}");
                    coord = Console.ReadLine();
                }

                // Indiquer au serveur que le client est prêt
                communicationClient.EnvoisMessage(deSe.Serialize("OK"));

                // Attendre la confirmation du serveur
                string confirmation = deSe.Deserialize(communicationClient.ReceptionMessage());
                if (confirmation != "pret")
                {
                    Console.WriteLine("Erreur de synchronisation avec le serveur.");
                    return;
                }

                // Envoyer ses coordonnées de bateau au serveur et recevoir celles de cellui-ci
                communicationClient.EnvoisMessage(deSe.Serialize(coord));
                string coordonneeAdversaire = deSe.Deserialize(communicationClient.ReceptionMessage());
                // Placer les bateaux adverses dans emplacementBateau (grille d'attaque)
                grilleAttaque.PlacerBateau(coordonneeAdversaire, out error);

                Console.Clear();
                while (!gagner)
                {
                    PrintGrilles();
                    bool touche;
                    // === TOUR DU CLIENT ===
                    do
                    {
                        Console.WriteLine("Entrez les coordonnées de votre tir (ex: A1) :");
                        string tir = Console.ReadLine();
                        while (!grilleAttaque.Tirer(tir, out error, out touche))
                        {
                            Console.WriteLine($"{error}");
                            tir = Console.ReadLine();
                        }
                        PrintGrilles();

                        communicationClient.EnvoisMessage(deSe.Serialize($"{tir}:{touche.ToString().ToLower()}"));

                        if (grilleAttaque.bateauAdversaireMort())
                        {
                            Console.WriteLine("Bravo, vous avez gagné !");
                            gagner = true;
                            break;
                        }
                        if (touche)
                            Console.WriteLine("Touché ! Vous pouvez rejouer.");
                    } while (touche && !gagner);

                    if (gagner)
                        break;

                    // === TOUR DU SERVEUR ===
                    bool toucheServeur;
                    do
                    {
                        string tirAdversaireMsg = deSe.Deserialize(communicationClient.ReceptionMessage());
                        if (tirAdversaireMsg == "Gagné")
                        {
                            Console.WriteLine("L'adversaire a perdu !");
                            gagner = false;
                            break;
                        }
                        string[] split = tirAdversaireMsg.Split(':');
                        string tirAdversaire = split[0];
                        toucheServeur = split.Length > 1 && split[1] == "true";

                        maGrille.MettreAJourGrille(tirAdversaire);
                        Console.WriteLine($"L'adversaire a tiré en {tirAdversaire}");
                        if (!maGrille.ToujoursVivant())
                        {
                            Console.WriteLine("Dommage, vous avez perdu !");
                            gagner = false;
                            break;
                        }
                        if (toucheServeur)
                            Console.WriteLine("L'adversaire a touché et rejoue !");
                    } while (toucheServeur && !gagner);

                    if (!maGrille.ToujoursVivant())
                        break;
                }

                // Synchronisation de fin de partie
                if (gagner)
                {
                    string re = deSe.Deserialize(communicationClient.ReceptionMessage());
                    if (re == "Gagné")
                    {
                        Console.WriteLine("L'adversaire a bien reçu votre victoire.");
                    }
                }

                // === DEMANDE DE REJOUER ===
                do
                {
                    Console.WriteLine("Voulez-vous rejouer ?");
                    Console.WriteLine("1.Oui");
                    Console.WriteLine("2.Non");
                    string choix = Console.ReadLine();
                    if (choix == "1")
                    {
                        communicationClient.EnvoisMessage(deSe.Serialize("1"));
                        demanderRejouer = false;
                        rejouer = true;
                    }
                    else if (choix == "2")
                    {
                        communicationClient.EnvoisMessage(deSe.Serialize("2"));
                        demanderRejouer = false;
                        rejouer = false;
                    }
                    else
                    {
                        Console.WriteLine("Choix invalide, veuillez réessayer.");
                        demanderRejouer = true;
                    }
                } while (demanderRejouer);
            }
        }

        public void PrintGrilles()
        {
            Console.Clear();
            Console.WriteLine("___ Bataille navale ___\n");
            Console.WriteLine("Grille d'attaque :");
            grilleAttaque.AfficherGrilleTir();
            Console.WriteLine("\nVotre grille de bateaux :");
            maGrille.AfficherMaGrilleBateau();
        }
    }
}