using System;
using System.Collections;
using System.Reflection;

namespace VenusMod
{
    public enum ResultatPlanning { Refuse, Effectue, Incertain }
    public interface IPlanningDilemmes { ResultatPlanning Affecter(object personne, bool travaille); }
    // Affectation native : ne modifie que repos/travail et respecte les limites du planning.
    public sealed class PlanningDilemmesJeu : IPlanningDilemmes
    {
        private readonly Type fille;
        private readonly FieldInfo occupation, liste, gnv, maximum, energieMin;
        private readonly MethodInfo energie, occupe;
        public PlanningDilemmesJeu(Type fille, Type recrutement, Type global)
        {
            if (fille == null || recrutement == null || global == null) throw new InvalidOperationException("Types de planning absents.");
            this.fille = fille;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            occupation = fille.GetField("morningOccupation", inst);
            energie = fille.GetMethod("GetEnergy", inst, null, Type.EmptyTypes, null);
            occupe = fille.GetMethod("IsBusy", inst, null, Type.EmptyTypes, null);
            liste = recrutement.GetField("recruitedGirlsList", stat);
            gnv = global.GetField("gnv", stat);
            maximum = gnv == null ? null : gnv.FieldType.GetField("MAX_WORKING_GIRLS", inst);
            energieMin = gnv == null ? null : gnv.FieldType.GetField("MIN_ENERGY", inst);
            if (occupation == null || !occupation.FieldType.IsEnum || energie == null || energie.ReturnType != typeof(float) || occupe == null || occupe.ReturnType != typeof(bool) ||
                liste == null || !typeof(IList).IsAssignableFrom(liste.FieldType) || maximum == null || maximum.FieldType != typeof(int) || energieMin == null || energieMin.FieldType != typeof(int) ||
                !Enum.IsDefined(occupation.FieldType, Enum.ToObject(occupation.FieldType, 0)) || !Enum.IsDefined(occupation.FieldType, Enum.ToObject(occupation.FieldType, 1)))
                throw new InvalidOperationException("Signatures du planning incompatibles.");
        }
        public ResultatPlanning Affecter(object personne, bool travaille)
        {
            if (personne == null || personne.GetType() != fille) return ResultatPlanning.Refuse;
            int etat, limite, minimum, count = 0, identites = 0;
            try
            {
                var girls = liste.GetValue(null) as IList; object bornes = gnv.GetValue(null);
                if (girls == null || bornes == null) return ResultatPlanning.Refuse;
                limite = (int)maximum.GetValue(bornes); minimum = (int)energieMin.GetValue(bornes);
                if (limite <= 0 || minimum < 0) return ResultatPlanning.Refuse;
                foreach (object g in girls)
                {
                    if (g == null || g.GetType() != fille) return ResultatPlanning.Refuse;
                    if (Object.ReferenceEquals(g, personne)) identites++;
                    if (Convert.ToInt32(occupation.GetValue(g)) == 1) count++;
                }
                if (identites != 1) return ResultatPlanning.Refuse;
                etat = Convert.ToInt32(occupation.GetValue(personne));
                if (etat != 0 && etat != 1) return ResultatPlanning.Refuse;
                if (travaille && etat == 0)
                {
                    float valeur = (float)energie.Invoke(personne, null);
                    if (Single.IsNaN(valeur) || Single.IsInfinity(valeur) || valeur <= minimum || count >= limite || (bool)occupe.Invoke(personne, null)) return ResultatPlanning.Refuse;
                }
                if ((travaille ? 1 : 0) == etat) return ResultatPlanning.Effectue;
            }
            catch { return ResultatPlanning.Refuse; }
            try
            {
                int cible = travaille ? 1 : 0;
                occupation.SetValue(personne, Enum.ToObject(occupation.FieldType, cible));
                return Convert.ToInt32(occupation.GetValue(personne)) == cible ? ResultatPlanning.Effectue : ResultatPlanning.Incertain;
            }
            catch { return ResultatPlanning.Incertain; }
        }
    }
}
