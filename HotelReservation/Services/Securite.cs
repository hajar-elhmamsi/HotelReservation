using System;
using System.Security.Cryptography;
using System.Text;

namespace HotelReservation.Services
{
    // Les mots de passe ne sont jamais stockés en clair : on stocke leur empreinte SHA-256.
    // Le script SQL utilise HASHBYTES('SHA2_256', ...) qui donne exactement le même résultat.
    public static class Securite
    {
        public static string Hacher(string motDePasse)
        {
            byte[] octets = SHA256.HashData(Encoding.UTF8.GetBytes(motDePasse));
            return Convert.ToHexString(octets);   // 64 caractères hexadécimaux en majuscules
        }
    }
}
