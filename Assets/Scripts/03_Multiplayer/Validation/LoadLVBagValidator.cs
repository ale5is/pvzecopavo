using System;
using SocketSave;

/// <summary>
/// Pure boundary validator for network-provided level-start data.
/// It intentionally has no UnityEngine or scene-manager dependency so the
/// protocol boundary can validate payloads before any gameplay/UI mutation.
/// </summary>
public static class LoadLVBagValidator
{
    public static bool TryValidate(LoadLVBag loadBag, out string error)
    {
        error = null;

        if (loadBag == null)
            return Fail("LoadLVBag es null.", out error);

        if (loadBag.LoadType != 0)
            return Fail("LoadLVBag.LoadType no corresponde a un inicio de nivel.", out error);

        // LvId is content-defined and custom levels may use sentinel IDs;
        // do not impose a numeric range that the level catalog does not own.
        if (loadBag.LvName == null || loadBag.LvName.Length > 128)
            return Fail("LoadLVBag.LvName es null o excede 128 caracteres.", out error);

        if (loadBag.ReconnectToken != null)
        {
            if (loadBag.ReconnectToken.Length > 64)
                return Fail("ReconnectToken excede el tamaño permitido.", out error);

            for (int i = 0; i < loadBag.ReconnectToken.Length; i++)
            {
                char tokenChar = loadBag.ReconnectToken[i];
                if (!((tokenChar >= 'A' && tokenChar <= 'Z') ||
                      (tokenChar >= 'a' && tokenChar <= 'z') ||
                      (tokenChar >= '0' && tokenChar <= '9') ||
                      tokenChar == '-' || tokenChar == '_'))
                    return Fail("ReconnectToken contiene caracteres no válidos.", out error);
            }
        }

        if (loadBag.NameList == null || loadBag.CardNumList == null)
            return Fail("LoadLVBag no contiene las listas de jugadores y cartas.", out error);

        if (loadBag.NameList.Count == 0 || loadBag.NameList.Count > 3)
            return Fail("NameList debe contener entre uno y tres jugadores.", out error);

        if (loadBag.NameList.Count != loadBag.CardNumList.Count)
            return Fail("NameList y CardNumList tienen cantidades diferentes.", out error);

        for (int i = 0; i < loadBag.NameList.Count; i++)
        {
            string playerName = loadBag.NameList[i];
            if (string.IsNullOrWhiteSpace(playerName) || playerName.Length > 64)
                return Fail("NameList contiene un nombre vacío o demasiado largo.", out error);

            for (int previous = 0; previous < i; previous++)
            {
                if (string.Equals(playerName, loadBag.NameList[previous], StringComparison.OrdinalIgnoreCase))
                    return Fail("NameList contiene identidades duplicadas.", out error);
            }

            for (int character = 0; character < playerName.Length; character++)
            {
                if (char.IsControl(playerName[character]))
                    return Fail("NameList contiene caracteres de control.", out error);
            }

            if (loadBag.CardNumList[i] < 0)
                return Fail("CardNumList contiene una cantidad negativa.", out error);
        }

        if (loadBag.BoolTypes == null || loadBag.BoolTypes.Count < 4)
            return Fail("BoolTypes debe contener las cuatro opciones de nivel.", out error);

        if (!Enum.IsDefined(typeof(BgmType), loadBag.dayBgm) ||
            !Enum.IsDefined(typeof(BgmType), loadBag.nightBgm))
            return Fail("LoadLVBag contiene un tipo de música desconocido.", out error);

        if (!Enum.IsDefined(typeof(BankType), loadBag.BankType) ||
            !Enum.IsDefined(typeof(SeedBankType), loadBag.SeedBankType))
            return Fail("LoadLVBag contiene un tipo de banco desconocido.", out error);

        if (loadBag.LoadMapTypes == null || loadBag.LoadMapTypes.Count == 0)
            return Fail("LoadMapTypes debe contener al menos un mapa.", out error);

        for (int i = 0; i < loadBag.LoadMapTypes.Count; i++)
        {
            MapType mapType = loadBag.LoadMapTypes[i];
            if (!Enum.IsDefined(typeof(MapType), mapType) || mapType == MapType.Nope)
                return Fail("LoadMapTypes contiene un mapa desconocido o vacío.", out error);
        }

        if (loadBag.LvSpStates != null)
        {
            for (int i = 0; i < loadBag.LvSpStates.Count; i++)
            {
                if (!Enum.IsDefined(typeof(LVSpState), loadBag.LvSpStates[i]))
                    return Fail("LvSpStates contiene un estado desconocido.", out error);
            }
        }

        if (loadBag.ZTypesSplit == null || loadBag.ZombieTypes == null)
            return Fail("LoadLVBag no contiene la distribución de zombis.", out error);

        // Empty splits are valid for PvP, IZombie and VaseBreaker payloads.
        if (loadBag.ZTypesSplit.Count != 0 &&
            loadBag.ZTypesSplit.Count != loadBag.LoadMapTypes.Count)
            return Fail("La cantidad de grupos de zombis no coincide con la cantidad de mapas.", out error);

        int totalZombieEntries = 0;
        for (int i = 0; i < loadBag.ZTypesSplit.Count; i++)
        {
            int splitLength = loadBag.ZTypesSplit[i];
            if (splitLength < 0 || splitLength > loadBag.ZombieTypes.Count - totalZombieEntries)
                return Fail("ZTypesSplit contiene una longitud inválida.", out error);

            totalZombieEntries += splitLength;
        }

        if (totalZombieEntries != loadBag.ZombieTypes.Count)
            return Fail("ZTypesSplit no coincide con la cantidad de ZombieTypes.", out error);

        for (int i = 0; i < loadBag.ZombieTypes.Count; i++)
        {
            if (!Enum.IsDefined(typeof(ZombieType), loadBag.ZombieTypes[i]))
                return Fail("ZombieTypes contiene un tipo de zombi desconocido.", out error);
        }

        return true;
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
