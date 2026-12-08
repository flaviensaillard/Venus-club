using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VenusMod
{
    // Données fictives propres au mod : ne représentent pas un client natif du jeu.
    [Serializable]
    public sealed class ClientIntrigue
    {
        public string Id;
        public string Nom;
        public string Trait;
    }
    public enum NaturePlainte { RefusIgnore = 1, Menaces = 2, Agression = 3, ViolencePhysique = 4, LimitesIgnorees = 5, Intimidation = 6 }
    public enum DecisionPlainte { Aucune = 0, Soutenir = 1, Ignorer = 2, Etouffer = 3 }
    [Serializable]
    public sealed class IncidentIntrigue
    {
        public string Id;
        public string ClientId;
        public string Personne;
        public string Temoin;
        public int Jour;
        public NaturePlainte Nature;
        public DecisionPlainte Decision;
        // Texte d'ambiance, non autoritatif : les faits structurés restent la référence.
        public string Narration;
        [OptionalField] public string DetailPlainte;
    }
    [Serializable]
    public sealed class SavoirIntrigue
    {
        public string Personne;
        public string IncidentId;
        public bool ConnaitDecision;
        [OptionalField] public bool ConnaitRetour;
        [OptionalField] public bool ConnaitPaiement;
    }
    public sealed class ContexteIncident
    {
        public string IncidentId, ClientNom, ClientTrait, Personne, DetailPlainte;
        public int Jour;
        public NaturePlainte Nature;
        public DecisionPlainte DecisionConnue;
        public bool ConnaitRetour, ConnaitPaiement;
    }

    public enum EtapeIntrigue { Plainte = 1, RetourClient = 2, SecondePlainte = 3, Confrontation = 4, Terminee = 5, Avertissement = 6, Revelation = 7, Alliee = 8 }
    public enum ChoixIntrigue { Soutenir = 1, Ignorer = 2, Couvrir = 3, InterdireRetour = 4, AccepterRetour = 5, ProtegerContrePaiement = 6, Ecouter = 7, Diviser = 8 }
    [Serializable]
    public sealed class DossierIntrigue
    {
        public string Id, IncidentInitial, IncidentSecond;
        [OptionalField] public string IncidentAvertissement;
        public int JourProchain, DernierChoixJour;
        public EtapeIntrigue Etape;
        public ChoixIntrigue ChoixInitial, ChoixRetour, ChoixSecond, ChoixFinal;
        [OptionalField] public ChoixIntrigue ChoixAvertissement;
        [OptionalField] public ChoixIntrigue ChoixRevelation, ChoixAlliee;
        [OptionalField] public bool SceneDejaOuverte;
        [OptionalField] public bool PropositionIAAppliquee;
        [OptionalField] public int PaiementProtection;
        [OptionalField] public bool EnergiePlainteInitiale, EnergiePlainteSeconde;
        [OptionalField] public int AideAllieePromise, AideAllieeVersee;
        [OptionalField] public bool AllieeResiste;
    }

    [DataContract]
    public sealed class PropositionClient
    {
        [DataMember(Name="nom")] public string Nom;
        [DataMember(Name="trait")] public string Trait;
        [DataMember(Name="nature")] public int Nature;
        [DataMember(Name="detail")] public string Detail;
    }

    public static class Intrigues
    {
        private static bool TexteValide(string s, int max) { return !String.IsNullOrWhiteSpace(s) && s.Trim().Length <= max && s.IndexOf('\0') < 0; }
        private static bool EtatValide(EtatPartie e, int jour)
        {
            return e != null && e.Actif && jour >= 0 && jour < Int32.MaxValue && (e.DernierJour < 0 || jour >= e.DernierJour);
        }
        // Vérifie l'identité unique dans la liste revalidée et la fiche persistée.
        private static bool PersonneValide(EtatPartie etat, IList<ProfilJeu> profils, string id)
        {
            if (profils == null || etat.Personnages == null || !TexteValide(id, 200)) return false;
            int profilsTrouves = 0, fichesTrouvees = 0;
            foreach (ProfilJeu p in profils)
                if (p != null && String.Equals(p.Dossier, id, StringComparison.OrdinalIgnoreCase))
                { if (p.Age < 18 || p.Source == null) return false; profilsTrouves++; }
            foreach (PersonnageEtat p in etat.Personnages)
                if (p != null && String.Equals(p.Identifiant, id, StringComparison.OrdinalIgnoreCase))
                { if (!p.Eligible) return false; fichesTrouvees++; }
            return profilsTrouves == 1 && fichesTrouvees == 1;
        }
        private static ClientIntrigue Client(EtatPartie etat, string id)
        {
            if (etat.ClientsIntrigues == null || !TexteValide(id, 80)) return null;
            ClientIntrigue trouve = null;
            foreach (ClientIntrigue c in etat.ClientsIntrigues)
                if (c != null && String.Equals(c.Id, id, StringComparison.Ordinal)) { if (trouve != null) return null; trouve = c; }
            return trouve;
        }
        private static IncidentIntrigue Incident(EtatPartie etat, string id)
        {
            if (etat.IncidentsIntrigues == null || !TexteValide(id, 80)) return null;
            IncidentIntrigue trouve = null;
            foreach (IncidentIntrigue i in etat.IncidentsIntrigues)
                if (i != null && String.Equals(i.Id, id, StringComparison.Ordinal)) { if (trouve != null) return null; trouve = i; }
            return trouve;
        }
        public static string AjouterClient(EtatPartie etat, int jour, string nom, string trait)
        {
            if (!EtatValide(etat, jour) || !TexteValide(nom, 80) || !TexteValide(trait, 300)) return null;
            if (etat.ClientsIntrigues == null) etat.ClientsIntrigues = new List<ClientIntrigue>();
            var client = new ClientIntrigue { Id = Guid.NewGuid().ToString("N"), Nom = nom.Trim(), Trait = trait.Trim() };
            etat.ClientsIntrigues.Add(client);
            return client.Id;
        }
        // Créer uniquement à partir d'un scénario déclaré par le mod, jamais d'une interaction de jeu supposée.
        public static string Signaler(EtatPartie etat, IList<ProfilJeu> profils, int jour, string clientId, string personne, string temoin, NaturePlainte nature)
        {
            if (!EtatValide(etat, jour) || Client(etat, clientId) == null || !PersonneValide(etat, profils, personne) ||
                !Enum.IsDefined(typeof(NaturePlainte), nature)) return null;
            if (!String.IsNullOrEmpty(temoin) && (String.Equals(personne, temoin, StringComparison.OrdinalIgnoreCase) || !PersonneValide(etat, profils, temoin))) return null;
            if (etat.IncidentsIntrigues == null) etat.IncidentsIntrigues = new List<IncidentIntrigue>();
            if (etat.SavoirsIntrigues == null) etat.SavoirsIntrigues = new List<SavoirIntrigue>();
            var i = new IncidentIntrigue { Id = Guid.NewGuid().ToString("N"), ClientId = clientId, Personne = personne, Temoin = temoin, Jour = jour, Nature = nature, DetailPlainte = DetailInitial(nature) };
            etat.IncidentsIntrigues.Add(i);
            etat.SavoirsIntrigues.Add(new SavoirIntrigue { Personne = personne, IncidentId = i.Id });
            if (!String.IsNullOrEmpty(temoin)) etat.SavoirsIntrigues.Add(new SavoirIntrigue { Personne = temoin, IncidentId = i.Id });
            return i.Id;
        }
        public static bool Decider(EtatPartie etat, IList<ProfilJeu> profils, int jour, string incidentId, DecisionPlainte decision)
        {
            if (!EtatValide(etat, jour) || (decision != DecisionPlainte.Soutenir && decision != DecisionPlainte.Ignorer && decision != DecisionPlainte.Etouffer)) return false;
            IncidentIntrigue i = Incident(etat, incidentId);
            if (i == null || i.Decision != DecisionPlainte.Aucune || jour < i.Jour || !PersonneValide(etat, profils, i.Personne) || Client(etat, i.ClientId) == null) return false;
            if (etat.SavoirsIntrigues == null) return false;
            SavoirIntrigue personne = null;
            foreach (SavoirIntrigue savoir in etat.SavoirsIntrigues)
                if (savoir != null && savoir.IncidentId == i.Id && String.Equals(savoir.Personne, i.Personne, StringComparison.OrdinalIgnoreCase))
                { if (personne != null) return false; personne = savoir; }
            if (personne == null) return false;
            i.Decision = decision;
            // La personne concernée connaît le choix annoncé ; une témoin ne l'apprend pas automatiquement.
            personne.ConnaitDecision = true;
            return true;
        }
        // Transmission volontaire d'une connaissance, seulement entre deux adultes revalidées.
        public static bool Transmettre(EtatPartie etat, IList<ProfilJeu> profils, int jour, string incidentId, string source, string destinataire)
        {
            if (!EtatValide(etat, jour) || String.Equals(source, destinataire, StringComparison.OrdinalIgnoreCase) ||
                !PersonneValide(etat, profils, source) || !PersonneValide(etat, profils, destinataire)) return false;
            IncidentIntrigue i = Incident(etat, incidentId);
            if (i == null || jour < i.Jour || Client(etat, i.ClientId) == null || etat.SavoirsIntrigues == null) return false;
            SavoirIntrigue s = null, d = null;
            foreach (SavoirIntrigue item in etat.SavoirsIntrigues)
            {
                if (item == null || item.IncidentId != incidentId) continue;
                if (String.Equals(item.Personne, source, StringComparison.OrdinalIgnoreCase)) { if (s != null) return false; s = item; }
                if (String.Equals(item.Personne, destinataire, StringComparison.OrdinalIgnoreCase)) { if (d != null) return false; d = item; }
            }
            if (s == null) return false;
            if (d == null) { d = new SavoirIntrigue { Personne = destinataire, IncidentId = incidentId }; etat.SavoirsIntrigues.Add(d); }
            d.ConnaitDecision = d.ConnaitDecision || s.ConnaitDecision;
            d.ConnaitRetour = d.ConnaitRetour || s.ConnaitRetour;
            d.ConnaitPaiement = d.ConnaitPaiement || s.ConnaitPaiement;
            return true;
        }
        public static ContexteIncident LirePour(EtatPartie etat, IList<ProfilJeu> profils, int jour, string incidentId, string personne)
        {
            if (!EtatValide(etat, jour) || !PersonneValide(etat, profils, personne) || etat.SavoirsIntrigues == null) return null;
            IncidentIntrigue i = Incident(etat, incidentId); if (i == null || jour < i.Jour) return null;
            ClientIntrigue c = Client(etat, i.ClientId);
            if (c == null || !TexteValide(c.Nom, 80) || !TexteValide(c.Trait, 300) || !Enum.IsDefined(typeof(NaturePlainte), i.Nature) ||
                !Enum.IsDefined(typeof(DecisionPlainte), i.Decision)) return null;
            SavoirIntrigue savoir = null;
            foreach (SavoirIntrigue s in etat.SavoirsIntrigues)
                if (s != null && s.IncidentId == i.Id && String.Equals(s.Personne, personne, StringComparison.OrdinalIgnoreCase))
                { if (savoir != null) return null; savoir = s; }
            if (savoir == null) return null;
            return new ContexteIncident { IncidentId = i.Id, ClientNom = c.Nom, ClientTrait = c.Trait, Personne = i.Personne,
                Jour = i.Jour, Nature = i.Nature, DetailPlainte = i.DetailPlainte, DecisionConnue = savoir.ConnaitDecision ? i.Decision : DecisionPlainte.Aucune, ConnaitRetour = savoir.ConnaitRetour, ConnaitPaiement = savoir.ConnaitPaiement };
        }
        // Le moteur est séparé du cycle Unity : seul un appelant ayant vérifié la fin
        // d'une soirée peut créer un dossier. Aucune mutation du jeu natif ici.
        public static string OuvrirDossier(EtatPartie etat, IList<ProfilJeu> profils, int jour, string nom, string trait, string personne, string temoin, NaturePlainte nature)
        {
            if (!EtatValide(etat, jour) || !TexteValide(nom, 80) || !TexteValide(trait, 300) ||
                !PersonneValide(etat, profils, personne) || !Enum.IsDefined(typeof(NaturePlainte), nature) ||
                (!String.IsNullOrEmpty(temoin) && (String.Equals(personne, temoin, StringComparison.OrdinalIgnoreCase) || !PersonneValide(etat, profils, temoin)))) return null;
            string client = AjouterClient(etat, jour, nom, trait);
            string incident = Signaler(etat, profils, jour, client, personne, temoin, nature);
            if (incident == null) return null;
            if (etat.DossiersIntrigues == null) etat.DossiersIntrigues = new List<DossierIntrigue>();
            var d = new DossierIntrigue { Id = Guid.NewGuid().ToString("N"), IncidentInitial = incident, JourProchain = jour, Etape = EtapeIntrigue.Plainte, DernierChoixJour = -1 };
            etat.DossiersIntrigues.Add(d); return d.Id;
        }
        private static DossierIntrigue Dossier(EtatPartie e, string id)
        {
            if (e == null || e.DossiersIntrigues == null || !TexteValide(id, 80)) return null;
            DossierIntrigue trouve = null;
            foreach (DossierIntrigue d in e.DossiersIntrigues)
                if (d != null && d.Id == id) { if (trouve != null) return null; trouve = d; }
            return trouve;
        }
        public static DossierIntrigue ProchainDossier(EtatPartie etat, int jour)
        {
            if (!EtatValide(etat, jour) || etat.DossiersIntrigues == null) return null;
            foreach (DossierIntrigue d in etat.DossiersIntrigues)
                if (d != null && d.JourProchain <= jour && (d.Etape == EtapeIntrigue.Plainte || d.Etape == EtapeIntrigue.RetourClient || d.Etape == EtapeIntrigue.SecondePlainte || d.Etape == EtapeIntrigue.Confrontation || d.Etape == EtapeIntrigue.Avertissement || d.Etape == EtapeIntrigue.Revelation || d.Etape == EtapeIntrigue.Alliee) && Dossier(etat, d.Id) == d) return d;
            return null;
        }
        // La témoin rapporte un avertissement avant l'entretien avec la personne concernée.
        // L'événement initial représente une plainte fictive déjà connue de cette témoin.
        public static bool PreparerAvertissement(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            if (d == null || d.Etape != EtapeIntrigue.Plainte || d.SceneDejaOuverte || initial == null || String.IsNullOrEmpty(initial.Temoin) ||
                jour >= Int32.MaxValue - 1 || Intrigues.LirePour(etat, profils, jour, initial.Id, initial.Temoin) == null) return false;
            string avertissement = Signaler(etat, profils, jour, initial.ClientId, initial.Temoin, null, NaturePlainte.Menaces);
            if (avertissement == null) return false;
            // L'incident initial est une éventualité pour le lendemain, pas une connaissance de la témoin aujourd'hui.
            etat.SavoirsIntrigues.RemoveAll(s => s != null && s.IncidentId == initial.Id && String.Equals(s.Personne, initial.Temoin, StringComparison.OrdinalIgnoreCase));
            initial.Jour = jour + 1;
            d.IncidentAvertissement = avertissement; d.Etape = EtapeIntrigue.Avertissement; return true;
        }
        // Les détails transmis à l'IA reflètent uniquement les savoirs de la locutrice.
        public static string ContexteScene(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue dossier, string personne)
        {
            if (!EtatValide(etat, jour) || dossier == null || Dossier(etat, dossier.Id) != dossier) return null;
            ContexteIncident premier = LirePour(etat, profils, jour, dossier.IncidentInitial, personne);
            if (premier == null) return null;
            var texte = new System.Text.StringBuilder();
            if (premier.ConnaitRetour) texte.Append("La locutrice sait que le patron a laissé revenir le client. ");
            if (premier.ConnaitPaiement) texte.Append("La locutrice sait que le patron a accepté un paiement pour protéger le client. ");
            ContexteIncident second = LirePour(etat, profils, jour, dossier.IncidentSecond, personne);
            if (second != null)
            {
                texte.Append("La locutrice connaît aussi cette autre plainte : ").Append(DescriptionNature(second.Nature)).Append(" ");
                if (second.DecisionConnue == DecisionPlainte.Soutenir) texte.Append("Le patron a soutenu la deuxième personne. ");
                if (second.DecisionConnue == DecisionPlainte.Ignorer) texte.Append("Le patron a ignoré la deuxième plainte. ");
                if (second.DecisionConnue == DecisionPlainte.Etouffer) texte.Append("Le patron a étouffé la deuxième plainte. ");
            }
            if (dossier.Etape == EtapeIntrigue.Revelation && second != null && String.Equals(second.Personne, personne, StringComparison.OrdinalIgnoreCase))
                texte.Append("La locutrice est la seconde personne qui rapporte une plainte, et vient d'apprendre les faits précédents. ");
            if (dossier.Etape == EtapeIntrigue.Alliee && second != null) texte.Append("La locutrice souhaite soutenir ses collègues. ");
            if (dossier.Etape == EtapeIntrigue.Confrontation && second != null && dossier.ChoixAlliee == ChoixIntrigue.Diviser)
                texte.Append(dossier.AllieeResiste ? "Une collègue continue de soutenir les victimes malgré les pressions du patron. " : "Une collègue a cessé de les soutenir. La locutrice ne connaît pas nécessairement la raison. ");
            return texte.ToString();
        }
        private static bool TextePropositionValide(string texte, int max)
        {
            if (!TexteValide(texte, max) || texte.IndexOfAny(new[] { '\r', '\n', '<', '>', '{', '}' }) >= 0) return false;
            foreach (char c in texte) if (Char.IsControl(c)) return false;
            return true;
        }
        public static bool PropositionValide(PropositionClient p)
        {
            return p != null && TextePropositionValide(p.Nom, 80) && TextePropositionValide(p.Trait, 160) && TextePropositionValide(p.Detail, 300) &&
                Enum.IsDefined(typeof(NaturePlainte), p.Nature) && p.Nature != 0;
        }
        // Une proposition tardive ne peut pas réécrire une histoire déjà présentée.
        public static bool AppliquerProposition(EtatPartie etat, int jour, string dossierId, PropositionClient proposition)
        {
            if (!EtatValide(etat, jour) || !PropositionValide(proposition)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            if (d == null || (d.Etape != EtapeIntrigue.Plainte && d.Etape != EtapeIntrigue.Avertissement) || d.SceneDejaOuverte || d.PropositionIAAppliquee || d.ChoixInitial != 0) return false;
            IncidentIntrigue incident = Incident(etat, d.IncidentInitial);
            if (incident == null || incident.Decision != DecisionPlainte.Aucune || !String.IsNullOrEmpty(incident.Narration)) return false;
            ClientIntrigue client = Client(etat, incident.ClientId);
            if (client == null) return false;
            client.Nom = proposition.Nom.Trim(); client.Trait = proposition.Trait.Trim(); incident.Nature = (NaturePlainte)proposition.Nature; incident.DetailPlainte = proposition.Detail.Trim();
            d.PropositionIAAppliquee = true; return true;
        }
        private static int NombreSavoirs(EtatPartie etat, string incident, string personne)
        {
            int n = 0;
            if (etat.SavoirsIntrigues != null) foreach (SavoirIntrigue s in etat.SavoirsIntrigues)
                if (s != null && s.IncidentId == incident && String.Equals(s.Personne, personne, StringComparison.OrdinalIgnoreCase)) n++;
            return n;
        }
        private static SavoirIntrigue SavoirUnique(EtatPartie etat, string incident, string personne)
        {
            SavoirIntrigue trouve = null;
            if (etat == null || etat.SavoirsIntrigues == null) return null;
            foreach (SavoirIntrigue s in etat.SavoirsIntrigues)
                if (s != null && s.IncidentId == incident && String.Equals(s.Personne, personne, StringComparison.OrdinalIgnoreCase))
                { if (trouve != null) return null; trouve = s; }
            return trouve;
        }
        // Une conversation explicite transmet les faits connus avant la scène de révélation.
        public static bool PreparerRevelation(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            IncidentIntrigue second = d == null ? null : Incident(etat, d.IncidentSecond);
            if (d == null || d.Etape != EtapeIntrigue.Revelation || jour < d.JourProchain || initial == null || second == null ||
                NombreSavoirs(etat, initial.Id, second.Personne) > 1 || LirePour(etat, profils, jour, initial.Id, initial.Personne) == null ||
                LirePour(etat, profils, jour, second.Id, second.Personne) == null) return false;
            return Transmettre(etat, profils, jour, initial.Id, initial.Personne, second.Personne);
        }
        public static bool PreparerAlliee(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            IncidentIntrigue second = d == null ? null : Incident(etat, d.IncidentSecond);
            if (d == null || d.Etape != EtapeIntrigue.Alliee || jour < d.JourProchain || initial == null || second == null ||
                !PersonneValide(etat, profils, initial.Temoin) || String.Equals(initial.Temoin, initial.Personne, StringComparison.OrdinalIgnoreCase) ||
                String.Equals(initial.Temoin, second.Personne, StringComparison.OrdinalIgnoreCase) ||
                LirePour(etat, profils, jour, initial.Id, initial.Personne) == null || LirePour(etat, profils, jour, second.Id, second.Personne) == null ||
                NombreSavoirs(etat, initial.Id, initial.Temoin) > 1 || NombreSavoirs(etat, second.Id, initial.Temoin) > 1) return false;
            return Transmettre(etat, profils, jour, initial.Id, initial.Personne, initial.Temoin) &&
                Transmettre(etat, profils, jour, second.Id, second.Personne, initial.Temoin);
        }
        // Si la témoin n'est plus disponible, ne pas bloquer toute la file pour toujours.
        public static bool PasserAllieeAbsente(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            if (d == null || initial == null || d.Etape != EtapeIntrigue.Alliee || jour < d.JourProchain || PersonneValide(etat, profils, initial.Temoin)) return false;
            d.Etape = EtapeIntrigue.Confrontation; return true;
        }
        // Sans seconde adulte admissible, ne jamais inventer une seconde victime.
        public static bool CloreSansSecondePersonne(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour) || profils == null) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            if (d == null || initial == null || d.Etape != EtapeIntrigue.SecondePlainte || jour < d.JourProchain || !String.IsNullOrEmpty(d.IncidentSecond)) return false;
            foreach (ProfilJeu p in profils)
                if (p != null && !String.Equals(p.Dossier, initial.Personne, StringComparison.OrdinalIgnoreCase) && PersonneValide(etat, profils, p.Dossier)) return false;
            d.Etape = EtapeIntrigue.Terminee; return true;
        }
        public static bool PreparerConfrontation(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            IncidentIntrigue second = d == null ? null : Incident(etat, d.IncidentSecond);
            if (d == null || d.Etape != EtapeIntrigue.Confrontation || jour < d.JourProchain || initial == null || second == null ||
                LirePour(etat, profils, jour, initial.Id, initial.Personne) == null || LirePour(etat, profils, jour, second.Id, second.Personne) == null ||
                NombreSavoirs(etat, initial.Id, second.Personne) > 1 || NombreSavoirs(etat, second.Id, initial.Personne) > 1) return false;
            return Transmettre(etat, profils, jour, initial.Id, initial.Personne, second.Personne) &&
                Transmettre(etat, profils, jour, second.Id, second.Personne, initial.Personne);
        }
        // Prépare la seconde plainte avant son affichage, pas au moment du choix.
        // L'appelant doit être au lendemain du retour autorisé et choisir une adulte distincte.
        public static bool PreparerSecondePlainte(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId, string secondePersonne)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            if (d == null || d.Etape != EtapeIntrigue.SecondePlainte || jour < d.JourProchain || jour <= d.DernierChoixJour || !String.IsNullOrEmpty(d.IncidentSecond)) return false;
            IncidentIntrigue initial = Incident(etat, d.IncidentInitial);
            if (initial == null || Client(etat, initial.ClientId) == null || !PersonneValide(etat, profils, initial.Personne) ||
                String.Equals(initial.Personne, secondePersonne, StringComparison.OrdinalIgnoreCase) || !PersonneValide(etat, profils, secondePersonne)) return false;
            string second = Signaler(etat, profils, jour, initial.ClientId, secondePersonne, null, NaturePlainte.Agression);
            if (second == null) return false;
            d.IncidentSecond = second; return true;
        }
        public static bool Choisir(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId, ChoixIntrigue choix, string secondePersonne)
        {
            // Le choix payant ne peut passer que par la transaction confirmée.
            if (choix == ChoixIntrigue.ProtegerContrePaiement) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            if (d != null && d.Etape == EtapeIntrigue.Alliee && choix == ChoixIntrigue.Ecouter) return false;
            return ChoisirInterne(etat, profils, jour, dossierId, choix, secondePersonne);
        }
        internal static bool PeutProtegerContrePaiement(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue d)
        {
            if (!EtatValide(etat, jour) || jour >= Int32.MaxValue - 1 || d == null || Dossier(etat, d.Id) != d ||
                ProchainDossier(etat, jour) != d || d.Etape != EtapeIntrigue.RetourClient ||
                jour < d.JourProchain || jour <= d.DernierChoixJour || d.ChoixRetour != 0 || d.PaiementProtection != 0) return false;
            IncidentIntrigue initial = Incident(etat, d.IncidentInitial);
            return initial != null && Client(etat, initial.ClientId) != null && PersonneValide(etat, profils, initial.Personne) &&
                LirePour(etat, profils, jour, initial.Id, initial.Personne) != null;
        }
        internal static bool ChoisirProtectionPayee(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue d)
        {
            if (!PeutProtegerContrePaiement(etat, profils, jour, d)) return false;
            if (!ChoisirInterne(etat, profils, jour, d.Id, ChoixIntrigue.ProtegerContrePaiement, null)) return false;
            d.PaiementProtection = TransactionProtection.Montant;
            return true;
        }
        internal static bool PeutVerserAlliee(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue d, string identite)
        {
            IncidentIntrigue initial = d == null ? null : Incident(etat, d.IncidentInitial);
            IncidentIntrigue second = d == null ? null : Incident(etat, d.IncidentSecond);
            return EtatValide(etat, jour) && jour < Int32.MaxValue - 1 && d != null && Dossier(etat, d.Id) == d && d.Etape == EtapeIntrigue.Alliee &&
                jour >= d.JourProchain && jour > d.DernierChoixJour && d.AideAllieeVersee == 0 && initial != null && second != null &&
                String.Equals(initial.Temoin, identite, StringComparison.OrdinalIgnoreCase) && PersonneValide(etat, profils, identite) &&
                LirePour(etat, profils, jour, initial.Id, identite) != null && LirePour(etat, profils, jour, second.Id, identite) != null;
        }
        internal static bool EnregistrerAideAlliee(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue d, string identite)
        {
            if (!PeutVerserAlliee(etat, profils, jour, d, identite) || !ChoisirInterne(etat, profils, jour, d.Id, ChoixIntrigue.Ecouter, identite)) return false;
            d.AideAllieeVersee = TransactionAide.Montant; d.AideAllieePromise = 0; return true;
        }
        private static bool ChoisirInterne(EtatPartie etat, IList<ProfilJeu> profils, int jour, string dossierId, ChoixIntrigue choix, string secondePersonne)
        {
            if (!EtatValide(etat, jour)) return false;
            DossierIntrigue d = Dossier(etat, dossierId);
            if (d == null || jour < d.JourProchain || jour <= d.DernierChoixJour || jour >= Int32.MaxValue - 1) return false;
            IncidentIntrigue initial = Incident(etat, d.IncidentInitial);
            if (initial == null || Client(etat, initial.ClientId) == null || !PersonneValide(etat, profils, initial.Personne)) return false;
            if (d.Etape == EtapeIntrigue.Avertissement)
            {
                string avertissement = String.IsNullOrEmpty(d.IncidentAvertissement) ? initial.Id : d.IncidentAvertissement; // anciens dossiers
                if ((choix != ChoixIntrigue.Ecouter && choix != ChoixIntrigue.Ignorer) || String.IsNullOrEmpty(initial.Temoin) ||
                    !String.Equals(initial.Temoin, secondePersonne, StringComparison.OrdinalIgnoreCase) ||
                    LirePour(etat, profils, jour, avertissement, initial.Temoin) == null) return false;
                d.ChoixAvertissement = choix;
                if (choix == ChoixIntrigue.Ecouter && !String.IsNullOrEmpty(d.IncidentAvertissement))
                {
                    // La prévention réussit : ne pas conserver une victime ou une agression jamais survenue.
                    etat.IncidentsIntrigues.Remove(initial);
                    etat.SavoirsIntrigues.RemoveAll(s => s != null && s.IncidentId == initial.Id);
                    d.Etape = EtapeIntrigue.Terminee;
                }
                else d.Etape = EtapeIntrigue.Plainte;
            }
            else if (d.Etape == EtapeIntrigue.Plainte)
            {
                DecisionPlainte decision = choix == ChoixIntrigue.Soutenir ? DecisionPlainte.Soutenir : choix == ChoixIntrigue.Ignorer ? DecisionPlainte.Ignorer : choix == ChoixIntrigue.Couvrir ? DecisionPlainte.Etouffer : DecisionPlainte.Aucune;
                if (decision == DecisionPlainte.Aucune || !Decider(etat, profils, jour, initial.Id, decision)) return false;
                d.ChoixInitial = choix; d.Etape = choix == ChoixIntrigue.Soutenir ? EtapeIntrigue.Terminee : EtapeIntrigue.RetourClient;
            }
            else if (d.Etape == EtapeIntrigue.RetourClient)
            {
                if (choix != ChoixIntrigue.InterdireRetour && choix != ChoixIntrigue.AccepterRetour && choix != ChoixIntrigue.ProtegerContrePaiement) return false;
                SavoirIntrigue savoir = SavoirUnique(etat, initial.Id, initial.Personne);
                if (savoir == null) return false;
                savoir.ConnaitRetour = choix != ChoixIntrigue.InterdireRetour;
                savoir.ConnaitPaiement = choix == ChoixIntrigue.ProtegerContrePaiement;
                d.ChoixRetour = choix; d.Etape = choix == ChoixIntrigue.InterdireRetour ? EtapeIntrigue.Terminee : EtapeIntrigue.SecondePlainte;
            }
            else if (d.Etape == EtapeIntrigue.SecondePlainte)
            {
                if (choix != ChoixIntrigue.Soutenir && choix != ChoixIntrigue.Ignorer && choix != ChoixIntrigue.Couvrir) return false;
                IncidentIntrigue second = Incident(etat, d.IncidentSecond);
                if (second == null || !String.Equals(second.ClientId, initial.ClientId, StringComparison.Ordinal) ||
                    !String.Equals(second.Personne, secondePersonne, StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(initial.Personne, second.Personne, StringComparison.OrdinalIgnoreCase) || !PersonneValide(etat, profils, second.Personne)) return false;
                DecisionPlainte decision = choix == ChoixIntrigue.Soutenir ? DecisionPlainte.Soutenir : choix == ChoixIntrigue.Ignorer ? DecisionPlainte.Ignorer : DecisionPlainte.Etouffer;
                if (!Decider(etat, profils, jour, second.Id, decision)) return false;
                d.ChoixSecond = choix; d.Etape = EtapeIntrigue.Revelation;
            }
            else if (d.Etape == EtapeIntrigue.Revelation)
            {
                IncidentIntrigue second = Incident(etat, d.IncidentSecond);
                if (second == null || (choix != ChoixIntrigue.Ecouter && choix != ChoixIntrigue.Diviser) ||
                    !String.Equals(second.Personne, secondePersonne, StringComparison.OrdinalIgnoreCase) ||
                    LirePour(etat, profils, jour, initial.Id, second.Personne) == null) return false;
                d.ChoixRevelation = choix;
                bool alliee = !String.IsNullOrEmpty(initial.Temoin) && !String.Equals(initial.Temoin, second.Personne, StringComparison.OrdinalIgnoreCase) &&
                    PersonneValide(etat, profils, initial.Temoin);
                d.Etape = alliee ? EtapeIntrigue.Alliee : EtapeIntrigue.Confrontation;
                if (alliee) d.AideAllieePromise = TransactionAide.Montant;
            }
            else if (d.Etape == EtapeIntrigue.Alliee)
            {
                IncidentIntrigue second = Incident(etat, d.IncidentSecond);
                if (second == null || (choix != ChoixIntrigue.Ecouter && choix != ChoixIntrigue.Diviser) ||
                    !String.Equals(initial.Temoin, secondePersonne, StringComparison.OrdinalIgnoreCase) ||
                    LirePour(etat, profils, jour, initial.Id, initial.Temoin) == null || LirePour(etat, profils, jour, second.Id, initial.Temoin) == null) return false;
                if (choix == ChoixIntrigue.Diviser && etat.Personnages != null)
                    foreach (var f in etat.Personnages) if (f != null && String.Equals(f.Identifiant, initial.Temoin, StringComparison.OrdinalIgnoreCase))
                    { d.AllieeResiste = f.Temperament == TemperamentMod.Directe || f.BienEtre < 40; break; }
                d.ChoixAlliee = choix; d.Etape = EtapeIntrigue.Confrontation;
            }
            else if (d.Etape == EtapeIntrigue.Confrontation)
            {
                IncidentIntrigue second = Incident(etat, d.IncidentSecond);
                if (second == null || !PersonneValide(etat, profils, second.Personne) || (choix != ChoixIntrigue.Ecouter && choix != ChoixIntrigue.Diviser)) return false;
                // Vérifier les deux sens avant toute mutation pour refuser les données ambiguës.
                if (LirePour(etat, profils, jour, initial.Id, initial.Personne) == null ||
                    LirePour(etat, profils, jour, second.Id, second.Personne) == null ||
                    NombreSavoirs(etat, initial.Id, second.Personne) > 1 || NombreSavoirs(etat, second.Id, initial.Personne) > 1) return false;
                // Les deux femmes échangent les faits et décisions connus avant la confrontation.
                if (!Transmettre(etat, profils, jour, initial.Id, initial.Personne, second.Personne) ||
                    !Transmettre(etat, profils, jour, second.Id, second.Personne, initial.Personne)) return false;
                d.ChoixFinal = choix; d.Etape = EtapeIntrigue.Terminee;
            }
            else return false;
            d.DernierChoixJour = jour; d.JourProchain = jour + 1; return true;
        }
        // Faits fictifs persistés dès la création ; jamais attribués à une interaction native.
        // Les anciens incidents sans détail restent inconnus : pas de réécriture rétroactive.
        public static string DetailInitial(NaturePlainte nature)
        {
            switch (nature)
            {
                case NaturePlainte.RefusIgnore: return "Après un refus de prolonger la prestation, le client a continué à insister malgré le refus.";
                case NaturePlainte.Menaces: return "Après un refus de prolonger la prestation, le client a menacé de créer des problèmes au club. Les mots exacts ne sont pas connus.";
                case NaturePlainte.Agression: return "La personne rapporte une agression par le client dans une cabine ; les gestes précis et blessures ne sont pas connus.";
                case NaturePlainte.ViolencePhysique: return "Après un désaccord pendant une prestation, la personne rapporte que le client l'a frappée ; les blessures ne sont pas connues.";
                case NaturePlainte.LimitesIgnorees: return "Pendant une prestation, la personne rapporte que le client a dépassé les limites convenues ; les gestes précis ne sont pas connus.";
                case NaturePlainte.Intimidation: return "Le client a menacé de lui faire perdre son travail si elle racontait l'incident ; les mots exacts ne sont pas connus.";
                default: return null;
            }
        }

        public static string DescriptionNature(NaturePlainte nature)
        {
            switch (nature)
            {
                case NaturePlainte.RefusIgnore: return "La personne concernée dit que le client a ignoré son refus au club.";
                case NaturePlainte.Menaces: return "La personne concernée rapporte des menaces après avoir refusé une demande du client au club.";
                case NaturePlainte.Agression: return "La personne concernée accuse ce client d'une agression au club.";
                case NaturePlainte.ViolencePhysique: return "La personne concernée accuse ce client de l'avoir frappée après un désaccord au club.";
                case NaturePlainte.LimitesIgnorees: return "La personne concernée rapporte que le client a dépassé les limites convenues pour la prestation.";
                case NaturePlainte.Intimidation: return "La personne concernée dit que le client a menacé de lui faire perdre son travail si elle parlait.";
                default: return null;
            }
        }
        // Texte de secours construit à partir des seules données structurées, sans action automatique.
        public static string TexteSecours(ContexteIncident contexte, string locutrice)
        {
            if (contexte == null || !TexteValide(locutrice, 200) || !TexteValide(contexte.ClientNom, 80)) return null;
            bool concerne = String.Equals(contexte.Personne, locutrice, StringComparison.OrdinalIgnoreCase);
            if (contexte.Nature == NaturePlainte.RefusIgnore)
                return concerne ? "Patron, " + contexte.ClientNom + " a ignoré mon refus. On doit en parler." : "Patron, il faut qu'on parle du refus ignoré par " + contexte.ClientNom + ".";
            if (contexte.Nature == NaturePlainte.Menaces)
                return concerne ? "Patron, " + contexte.ClientNom + " m'a menacée au club. Je veux que tu m'écoutes." : "Patron, je veux te parler des menaces signalées au sujet de " + contexte.ClientNom + ".";
            if (contexte.Nature == NaturePlainte.Agression)
                return concerne ? "Patron, j'accuse " + contexte.ClientNom + " de m'avoir agressée au club. Je veux que tu m'écoutes." : "Patron, il faut parler de l'accusation contre " + contexte.ClientNom + ".";
            if (contexte.Nature == NaturePlainte.ViolencePhysique)
                return concerne ? "Patron, " + contexte.ClientNom + " m'a frappée après qu'on s'est disputés. Je veux que tu m'écoutes." : "Patron, il faut parler des coups signalés à propos de " + contexte.ClientNom + ".";
            if (contexte.Nature == NaturePlainte.LimitesIgnorees)
                return concerne ? "Patron, " + contexte.ClientNom + " a dépassé les limites qu'on avait convenues. Ce n'est pas acceptable." : "Patron, il faut parler des limites que " + contexte.ClientNom + " aurait dépassées.";
            if (contexte.Nature == NaturePlainte.Intimidation)
                return concerne ? "Patron, " + contexte.ClientNom + " m'a dit que je perdrais mon boulot si je parlais. Tu vas le laisser faire ?" : "Patron, il faut parler des menaces sur l'emploi liées à " + contexte.ClientNom + ".";
            return null;
        }
        public static bool EnregistrerNarration(EtatPartie etat, int jour, string incidentId, string narration)
        {
            if (!EtatValide(etat, jour) || !TexteValide(narration, 500)) return false;
            IncidentIntrigue i = Incident(etat, incidentId);
            if (i == null || jour < i.Jour || !String.IsNullOrEmpty(i.Narration)) return false;
            i.Narration = narration.Trim(); return true;
        }
    }
    public interface IEncaissementProtection
    {
        bool Disponible { get; }
        // false garantit l'absence de mutation ; une exception signifie résultat incertain.
        bool EncaisserProtection();
    }
    public enum ResultatProtection { Refuse, Effectue, Incertain }
    public static class TransactionProtection
    {
        public const int Montant = 500;
        public static ResultatProtection Confirmer(EtatPartie etat, IList<ProfilJeu> profils, int jour, DossierIntrigue dossier, IEncaissementProtection economie)
        {
            if (economie == null || !economie.Disponible || !Intrigues.PeutProtegerContrePaiement(etat, profils, jour, dossier)) return ResultatProtection.Refuse;
            try
            {
                if (!economie.EncaisserProtection()) return ResultatProtection.Refuse;
                // Après une mutation économique, tout résultat autre que succès est incertain.
                return Intrigues.ChoisirProtectionPayee(etat, profils, jour, dossier) ? ResultatProtection.Effectue : ResultatProtection.Incertain;
            }
            catch (Exception) { return ResultatProtection.Incertain; }
        }
    }

    public static class TransactionAlliee
    {
        public static ResultatAide Confirmer(EtatPartie e, IList<ProfilJeu> profils, int jour, DossierIntrigue d, string id, IDepenseAide economie)
        {
            if (economie == null || !economie.DisponibleAide || !Intrigues.PeutVerserAlliee(e, profils, jour, d, id)) return ResultatAide.Refuse;
            ProfilJeu p = null;
            foreach (var candidat in profils) if (candidat != null && String.Equals(candidat.Dossier, id, StringComparison.OrdinalIgnoreCase)) { if (p != null) return ResultatAide.Refuse; p = candidat; }
            if (p == null || p.Source == null) return ResultatAide.Refuse;
            try
            {
                if (!economie.VerserAide(p.Source)) return ResultatAide.Refuse;
                return Intrigues.EnregistrerAideAlliee(e, profils, jour, d, id) ? ResultatAide.Effectue : ResultatAide.Incertain;
            }
            catch (Exception) { return ResultatAide.Incertain; }
        }
    }

}
