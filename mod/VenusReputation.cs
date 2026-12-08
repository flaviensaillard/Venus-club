using System;
using System.Reflection;

namespace VenusMod
{
    public enum ResultatReputation { Refuse, Effectue, Incertain }
    public interface IReputationIntrigue { bool Disponible { get; } ResultatReputation Perdre(); }
    public sealed class ReputationIntrigueJeu : IReputationIntrigue
    {
        private readonly MethodInfo lire, ajouter;
        private readonly FieldInfo global, minimum;
        public bool Disponible { get; private set; }
        public ReputationIntrigueJeu(Type club, Type donnees)
        {
            if (club == null || donnees == null) throw new InvalidOperationException("Types de réputation absents.");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            lire = club.GetMethod("GetReputation", flags, null, Type.EmptyTypes, null);
            ajouter = club.GetMethod("AddToReputation", flags, null, new[] { typeof(float) }, null);
            global = donnees.GetField("gnv", flags);
            minimum = global == null ? null : global.FieldType.GetField("REPUTATION_MIN", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (lire == null || lire.ReturnType != typeof(float) || ajouter == null || ajouter.ReturnType != typeof(void) || minimum == null || minimum.FieldType != typeof(int))
                throw new InvalidOperationException("Signatures de réputation incompatibles.");
            Disponible = true;
        }
        public ResultatReputation Perdre()
        {
            if (!Disponible) return ResultatReputation.Refuse;
            float avant; int min;
            try
            {
                object g = global.GetValue(null); if (g == null) return ResultatReputation.Refuse;
                min = (int)minimum.GetValue(g); avant = (float)lire.Invoke(null, null);
                if (Single.IsNaN(avant) || Single.IsInfinity(avant) || avant < min) return ResultatReputation.Refuse;
                if (avant == min) return ResultatReputation.Effectue;
            }
            catch { return ResultatReputation.Refuse; }
            try
            {
                ajouter.Invoke(null, new object[] { -1f });
                float apres = (float)lire.Invoke(null, null);
                if (Single.IsNaN(apres) || Single.IsInfinity(apres) || Math.Abs(apres - Math.Max(min, avant - 1f)) > 0.001f) throw new InvalidOperationException("Réputation non confirmée.");
                return ResultatReputation.Effectue;
            }
            catch { Disponible = false; return ResultatReputation.Incertain; }
        }
    }
}
