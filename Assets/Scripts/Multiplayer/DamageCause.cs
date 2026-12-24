namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — CON QUÉ te han dado (además del <see cref="DamageType"/>). Decide
    ///  cómo muere la rata («cada arma mata a su manera») y qué se le queda
    ///  clavado («lo que te dan, se te queda»). Solo lo usa el servidor.
    /// </summary>
    public enum DamageCause : byte
    {
        Ninguna, Flecha, Bayoneta, Bate, Puno, Picana, Mordisco, Bala, Escopeta, Franco,
        Aplastada, Gusano, Carro, Avispas, Bumeran, Soplete, QuesoSanto, Queso, Platano,
        Fuegos, Napalm, Meteoro, Cristal, Moab, Radiacion, Huesos, Granizo, Desatascador,
    }

    /// <summary>Lo que se queda clavado en la rata el resto de la partida (4 bits: máximo 15).</summary>
    public enum StuckKind : byte
    {
        Nada, Flecha, Navaja, Pala, Desatascador, Bumeran, Astilla, Metralla, Varilla, Aguijon, Cristal, Tirita, Hueso, Dentadura, Queso, Platano,
    }
}
