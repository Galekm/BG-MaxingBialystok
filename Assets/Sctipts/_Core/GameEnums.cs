namespace OneHundredDays.Core
{
    public enum StatType
    {
        Samopoczucie = 0,   // Bazowo: 10/100
        Kondycja = 1,       // Bazowo: 5/100
        Samoakceptacja = 2, // Bazowo: 0/100
        Sila = 3,           // Bazowo: 20/100
        Zdrowie = 4,        // Bazowo: 12/100
        Energia = 5         // Bazowo: 15/100 (najważniejsza statystyka)
    }

    public enum CharacterId
    {
        Piotrula = 0,       // Przyjaciel z podstawówki, kawoholik
        Kasia = 1,          // Baristka w kawiarni (wątek romantyczny)
        BabciaBogusia = 2,  // Babcia Adama (obiady w niedzielę)
        Gigi = 3,           // Wewnętrzny mentor-zjawa Adama
        SasiadMarek = 4,    // Schizofrenik (obniża energię przy rozmowie)
        JacekOwczarek = 5,  // Popularny twórca na siłowni (boost energii i samopoczucia)
        KacperKozlarz = 6,  // Ultramaratonista w parku
        Wisard = 7          // Bezdomny w parku/osiedlu (odwzajemnia czyny)
    }

    public enum DayPhase
    {
        Poranek,
        PlanDnia,
        Wykonanie,
        Wieczor,
        Podsumowanie
    }

    public enum EndingType
    {
        A_PograzanieSie,
        B_PozostanieWMiejscu,
        B2_FormaBezSpokoju,
        C_OsiagniecieCelu
    }
}
