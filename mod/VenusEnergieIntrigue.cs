using System;
using System.Reflection;

namespace VenusMod
{
    public enum ResultatEnergie { Refuse, Effectue, Incertain }
    public interface IEnergieIntrigue { ResultatEnergie Appliquer(object personne); }
    public sealed class EnergieIntrigueJeu : IEnergieIntrigue
    {
        private readonly Type fille;
        private readonly MethodInfo lire, ajouter;
        private readonly FieldInfo global, minimum, maximum;
        public EnergieIntrigueJeu(Type fille, Type donnees)
        {
            if (fille == null || donnees == null) throw new InvalidOperationException("Types d'énergie absents.");
            this.fille = fille;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            lire = fille.GetMethod("GetEnergy", inst, null, Type.EmptyTypes, null);
            ajouter = fille.GetMethod("AddToEnergy", inst, null, new[] { typeof(float) }, null);
            global = donnees.GetField("gnv", stat);
            minimum = global == null ? null : global.FieldType.GetField("MIN_ENERGY", inst);
            maximum = global == null ? null : global.FieldType.GetField("MAX_ENERGY", inst);
            if (lire == null || lire.ReturnType != typeof(float) || ajouter == null || ajouter.ReturnType != typeof(void) ||
                minimum == null || minimum.FieldType != typeof(int) || maximum == null || maximum.FieldType != typeof(int))
                throw new InvalidOperationException("Signatures d'énergie incompatibles.");
        }
        public ResultatEnergie Appliquer(object personne)
        {
            if (personne == null || personne.GetType() != fille) return ResultatEnergie.Refuse;
            float avant; int min, max;
            try
            {
                var g = global.GetValue(null); if (g == null) return ResultatEnergie.Refuse;
                min = (int)minimum.GetValue(g); max = (int)maximum.GetValue(g); avant = (float)lire.Invoke(personne, null);
                if (min >= max || Single.IsNaN(avant) || Single.IsInfinity(avant) || avant < min) return ResultatEnergie.Refuse;
                if (avant == min) return ResultatEnergie.Effectue;
            }
            catch { return ResultatEnergie.Refuse; }
            try
            {
                ajouter.Invoke(personne, new object[] { -5f });
                float apres = (float)lire.Invoke(personne, null);
                return !Single.IsNaN(apres) && !Single.IsInfinity(apres) && Math.Abs(apres - Math.Max(min, avant - 5f)) < 0.001f ? ResultatEnergie.Effectue : ResultatEnergie.Incertain;
            }
            catch { return ResultatEnergie.Incertain; }
        }
    }
}
