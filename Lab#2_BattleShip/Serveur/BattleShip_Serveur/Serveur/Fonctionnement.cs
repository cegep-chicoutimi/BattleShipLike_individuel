using BattleShip;

namespace Serveur
{
    public class Fonctionnement
    {
        CommunicationServeur communicationServeur = new CommunicationServeur();
        De_Serialisation deSe = new De_Serialisation();
        bool reponse;
        GrilleBattle maGrille;
        GrilleBattle grilleAttaque;
        bool rejouer = true;
        bool gagner;
        string error;

        public void Sequence()
        {
            Console.Clear();
            communicationServeur.StartListening();

            do
            {
                rejouer = true;
                while (rejouer)
                {
                    // Réception de la taille de la grille
                    string tailleGrille = deSe.Deserialize(communicationServeur.ReceptionMessage(out reponse));
                    string[] tailles = tailleGrille.Split(',');
                    int lignes = int.Parse(tailles[0]);
                    int colonnes = int.Parse(tailles[1]);
                    Console.Clear();
                    maGrille = new GrilleBattle(lignes, colonnes);
                    grilleAttaque = new GrilleBattle(lignes, colonnes);
                    gagner = false;

                    // === PHASE DE PLACEMENT DES BATEAUX ===
                    Console.WriteLine("Placez vos bateaux (ex: A1 B1 pour un bateau horizontal) :");
                    string coord = Console.ReadLine();
                    while (!maGrille.PlacerBateau(coord, out error))
                    {
                        Console.WriteLine($"{error}, réessayez :");
                        coord = Console.ReadLine();
                    }

                    // === SYNCHRONISATION AVEC LE CLIENT ===
                    string messageClient = communicationServeur.ReceptionMessage(out reponse);
                    messageClient = messageClient.Trim().ToLower();
                    if (messageClient.Contains("ok"))
                    {
                        communicationServeur.EnvoisMessage(deSe.Serialize("pret"));
                    }
                    else
                    {
                        Console.WriteLine("Erreur de synchronisation avec le client.");
                        return;
                    }
                    // Recevoir les coordonnées de bateau du client et envoyer les siennes
                    string coordAdversaire = deSe.Deserialize(communicationServeur.ReceptionMessage(out reponse));
                    communicationServeur.EnvoisMessage(deSe.Serialize(coord));
                    // Placer les bateaux adverses dans emplacementBateau (grille d'attaque)
                    grilleAttaque.PlacerBateau(coordAdversaire, out error);

                    Console.Clear();
                    // === BOUCLE DE JEU ===
                    while (!gagner)
                    {
                        PrintGrilles();

                        // === TOUR DU CLIENT ===
                        bool toucheClient;
                        do
                        {
                            string tirClientMsg = deSe.Deserialize(communicationServeur.ReceptionMessage(out reponse));
                            string[] split = tirClientMsg.Split(':');
                            string tirClient = split[0];
                            toucheClient = split.Length > 1 && split[1] == "true";

                            maGrille.MettreAJourGrille(tirClient);
                            PrintGrilles();
                            Console.WriteLine($"Le client a tiré en {tirClient}");

                            if (!maGrille.ToujoursVivant())
                            {
                                Console.WriteLine("Dommage, vous avez perdu !");
                                gagner = false;
                                break;
                            }
                            if (toucheClient)
                                Console.WriteLine("Le client a touché et rejoue !");
                        } while (toucheClient && !gagner);

                        if (!maGrille.ToujoursVivant())
                            break;

                        // === TOUR DU SERVEUR ===
                        bool touche;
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

                            communicationServeur.EnvoisMessage(deSe.Serialize($"{tir}:{touche.ToString().ToLower()}"));

                            if (grilleAttaque.bateauAdversaireMort())
                            {
                                Console.WriteLine("Bravo, vous avez gagné !");
                                gagner = true;
                                break;
                            }
                            if (touche)
                                Console.WriteLine("Touché ! Vous pouvez rejouer.");
                        } while (touche && !gagner);
                    }

                    // Synchronisation de fin de partie
                    if (!maGrille.ToujoursVivant())
                    {
                        communicationServeur.EnvoisMessage(deSe.Serialize("Gagné"));
                    }

                    // === RECEPTION DE REJOUER ===
                    string reponseClient = deSe.Deserialize(communicationServeur.ReceptionMessage(out reponse));
                    if (reponseClient == "1")
                    {
                        rejouer = true;
                    }
                    else if (reponseClient == "2")
                    {
                        rejouer = false;
                        Console.Clear();
                        communicationServeur.FermerConnexion();
                        communicationServeur.StartListening();
                    }
                }
            } while (true);
        }

        // Méthode pour afficher les grilles
        public void PrintGrilles()
        {
            Console.Clear();
            Console.WriteLine("--- Bataille navale ---\n");
            Console.WriteLine("Grille d'attaque :");
            grilleAttaque.AfficherGrilleTir();
            Console.WriteLine("\nVotre grille de bateaux :");
            maGrille.AfficherMaGrilleBateau();
        }
    }
}