using System.Data;

namespace HotelReservation.Donnees
{
    // Interface (cours 6) : toutes les classes d'accès aux données
    // s'engagent à fournir les 4 opérations CRUD.
    public interface IGestion<T>
    {
        DataTable GetAll();
        int Ajouter(T objet);
        void Modifier(T objet);
        void Supprimer(int id);
    }
}
