using System;
using System.Collections.Generic;

/// <summary>Canonical achievement order and Spanish display copy.</summary>
public static class AchievementCatalog
{
    private static readonly Acvname[] displayOrder =
    {
        Acvname.Potato5, Acvname.Cherry25, Acvname.Popcorn4, Acvname.Squash10,
        Acvname.ClickMoney100, Acvname.SunFull, Acvname.RollNut5, Acvname.Plant49,
        Acvname.UnitAsOne, Acvname.Sunflower200, Acvname.Money100w, Acvname.LuckCorn5,
        Acvname.UltimateKill, Acvname.CheatSquash50, Acvname.ChaosZombie,
        Acvname.FlatSquash, Acvname.IceShroom20
    };

    private static readonly IReadOnlyList<Acvname> readOnlyDisplayOrder = Array.AsReadOnly(displayOrder);
    public static IReadOnlyList<Acvname> DisplayOrder => readOnlyDisplayOrder;

    public static string GetName(Acvname achievement)
    {
        switch (achievement)
        {
            case Acvname.Potato5: return "Puréc de papa";
            case Acvname.Cherry25: return "Hermanos explosivos";
            case Acvname.Popcorn4: return "Palomitas de maíz";
            case Acvname.Squash10: return "Golpe aplastante";
            case Acvname.ClickMoney100: return "Tacaño";
            case Acvname.SunFull: return "Casa llena de sol";
            case Acvname.RollNut5: return "Cinco estrellas";
            case Acvname.Plant49: return "Cazador de plantas";
            case Acvname.UnitAsOne: return "Todos como uno";
            case Acvname.Sunflower200: return "Brillo deslumbrante";
            case Acvname.Money100w: return "Millonario";
            case Acvname.LuckCorn5: return "Maíz de la suerte";
            case Acvname.UltimateKill: return "Eliminación extrema";
            case Acvname.CheatSquash50: return "El arte del engaño";
            case Acvname.ChaosZombie: return "Zombi caótico";
            case Acvname.FlatSquash: return "Aplastado al revés";
            case Acvname.IceShroom20: return "Asesino de sangre fría";
            default: return "???";
        }
    }

    public static string GetDescription(Acvname achievement)
    {
        switch (achievement)
        {
            case Acvname.Potato5: return "Haz que una Mina de patata explote y lance por los aires a 5 zombis de una vez.";
            case Acvname.Cherry25: return "Mata con una sola Bomba cereza a 25 zombis normales al mismo tiempo.";
            case Acvname.Popcorn4: return "Mata con un solo proyectil de Mazorcañón a 4 zombis gigantes al mismo tiempo.";
            case Acvname.Squash10: return "Aplasta a 10 zombis de una vez con una Calabaza.";
            case Acvname.ClickMoney100: return "Recoge dinero 100 veces seguidas sin dejar que ninguna moneda desaparezca.";
            case Acvname.SunFull: return "Gana un nivel teniendo 10000 o más soles restantes.";
            case Acvname.RollNut5: return "Haz que una Nuez derribe a 5 zombis.";
            case Acvname.Plant49: return "Consigue 49 plantas.";
            case Acvname.UnitAsOne: return "Completa un nivel de tres mapas junto con otros tres jugadores.";
            case Acvname.Sunflower200: return "Haz que un Girasol produzca 200 soles o más de una vez.";
            case Acvname.Money100w: return "Consigue un millón de monedas.";
            case Acvname.LuckCorn5: return "Haz que un Lanzamaíz lance 5 proyectiles de mantequilla seguidos.";
            case Acvname.UltimateKill: return "Mata a un zombi justo cuando está a punto de entrar en tu casa. (Actualmente no disponible)";
            case Acvname.CheatSquash50: return "Haz que una Calabaza sea engañada 50 veces. (Actualmente no disponible)";
            case Acvname.ChaosZombie: return "Haz que un zombi tenga al mismo tiempo los efectos de encantamiento, mantequilla, aturdimiento y congelación.";
            case Acvname.FlatSquash: return "Haz que una Calabaza sea aplastada.";
            case Acvname.IceShroom20: return "Congela hasta la muerte a 20 zombis normales usando una Hielaguisante.";
            default: return "???";
        }
    }
}
