/// <summary>Compile-time dispatch for the 125 built-in level definitions. Keeps private level methods reachable under IL2CPP stripping.</summary>
public partial class LV
{
    private static class BuiltInLevelMethodCatalog
    {
        private static readonly int[] supportedIds =
        {
            10001, 10002, 10003, 10004, 10005, 10006, 10007, 10008, 10009, 10010,
            10011, 10012, 10013, 10014, 10015, 10016, 10017, 10018, 10019, 10020,
            10021, 10022, 10023, 10024, 10025, 10026, 10027, 10028, 10029, 10030,
            10031, 10032, 10033, 10034, 10035, 10036, 10037, 10038, 10039, 10040,
            10041, 10042, 10043, 10044, 10045, 10046, 10047, 10048, 10049, 10050,
            10051, 10052, 10053, 10054, 10055, 11001, 11002, 11003, 11004, 11005,
            11006, 11007, 11008, 11009, 11010, 11011, 11012, 11013, 11014, 11015,
            11016, 11017, 11018, 11019, 11020, 11021, 11022, 11023, 11024, 11025,
            11026, 11027, 11028, 11029, 11030, 11031, 11032, 11033, 11034, 11035,
            12001, 12002, 12003, 12004, 12005, 12006, 12007, 12008, 12009, 12010,
            20001, 20002, 20003, 20004, 20005, 20006, 20007, 20008, 20009, 20010,
            20011, 20012, 20013, 20014, 20015, 20016, 20017, 20018, 20019, 20020,
            20021, 20022, 20023, 20024, 20025,
        };

        public static int[] GetSupportedIds()
        {
            return (int[])supportedIds.Clone();
        }

        public static bool TryDispatch(LV owner, int levelId)
        {
            switch (levelId)
            {
                case 10001:
                    owner.LV10001();
                    return true;
                case 10002:
                    owner.LV10002();
                    return true;
                case 10003:
                    owner.LV10003();
                    return true;
                case 10004:
                    owner.LV10004();
                    return true;
                case 10005:
                    owner.LV10005();
                    return true;
                case 10006:
                    owner.LV10006();
                    return true;
                case 10007:
                    owner.LV10007();
                    return true;
                case 10008:
                    owner.LV10008();
                    return true;
                case 10009:
                    owner.LV10009();
                    return true;
                case 10010:
                    owner.LV10010();
                    return true;
                case 10011:
                    owner.LV10011();
                    return true;
                case 10012:
                    owner.LV10012();
                    return true;
                case 10013:
                    owner.LV10013();
                    return true;
                case 10014:
                    owner.LV10014();
                    return true;
                case 10015:
                    owner.LV10015();
                    return true;
                case 10016:
                    owner.LV10016();
                    return true;
                case 10017:
                    owner.LV10017();
                    return true;
                case 10018:
                    owner.LV10018();
                    return true;
                case 10019:
                    owner.LV10019();
                    return true;
                case 10020:
                    owner.LV10020();
                    return true;
                case 10021:
                    owner.LV10021();
                    return true;
                case 10022:
                    owner.LV10022();
                    return true;
                case 10023:
                    owner.LV10023();
                    return true;
                case 10024:
                    owner.LV10024();
                    return true;
                case 10025:
                    owner.LV10025();
                    return true;
                case 10026:
                    owner.LV10026();
                    return true;
                case 10027:
                    owner.LV10027();
                    return true;
                case 10028:
                    owner.LV10028();
                    return true;
                case 10029:
                    owner.LV10029();
                    return true;
                case 10030:
                    owner.LV10030();
                    return true;
                case 10031:
                    owner.LV10031();
                    return true;
                case 10032:
                    owner.LV10032();
                    return true;
                case 10033:
                    owner.LV10033();
                    return true;
                case 10034:
                    owner.LV10034();
                    return true;
                case 10035:
                    owner.LV10035();
                    return true;
                case 10036:
                    owner.LV10036();
                    return true;
                case 10037:
                    owner.LV10037();
                    return true;
                case 10038:
                    owner.LV10038();
                    return true;
                case 10039:
                    owner.LV10039();
                    return true;
                case 10040:
                    owner.LV10040();
                    return true;
                case 10041:
                    owner.LV10041();
                    return true;
                case 10042:
                    owner.LV10042();
                    return true;
                case 10043:
                    owner.LV10043();
                    return true;
                case 10044:
                    owner.LV10044();
                    return true;
                case 10045:
                    owner.LV10045();
                    return true;
                case 10046:
                    owner.LV10046();
                    return true;
                case 10047:
                    owner.LV10047();
                    return true;
                case 10048:
                    owner.LV10048();
                    return true;
                case 10049:
                    owner.LV10049();
                    return true;
                case 10050:
                    owner.LV10050();
                    return true;
                case 10051:
                    owner.LV10051();
                    return true;
                case 10052:
                    owner.LV10052();
                    return true;
                case 10053:
                    owner.LV10053();
                    return true;
                case 10054:
                    owner.LV10054();
                    return true;
                case 10055:
                    owner.LV10055();
                    return true;
                case 11001:
                    owner.LV11001();
                    return true;
                case 11002:
                    owner.LV11002();
                    return true;
                case 11003:
                    owner.LV11003();
                    return true;
                case 11004:
                    owner.LV11004();
                    return true;
                case 11005:
                    owner.LV11005();
                    return true;
                case 11006:
                    owner.LV11006();
                    return true;
                case 11007:
                    owner.LV11007();
                    return true;
                case 11008:
                    owner.LV11008();
                    return true;
                case 11009:
                    owner.LV11009();
                    return true;
                case 11010:
                    owner.LV11010();
                    return true;
                case 11011:
                    owner.LV11011();
                    return true;
                case 11012:
                    owner.LV11012();
                    return true;
                case 11013:
                    owner.LV11013();
                    return true;
                case 11014:
                    owner.LV11014();
                    return true;
                case 11015:
                    owner.LV11015();
                    return true;
                case 11016:
                    owner.LV11016();
                    return true;
                case 11017:
                    owner.LV11017();
                    return true;
                case 11018:
                    owner.LV11018();
                    return true;
                case 11019:
                    owner.LV11019();
                    return true;
                case 11020:
                    owner.LV11020();
                    return true;
                case 11021:
                    owner.LV11021();
                    return true;
                case 11022:
                    owner.LV11022();
                    return true;
                case 11023:
                    owner.LV11023();
                    return true;
                case 11024:
                    owner.LV11024();
                    return true;
                case 11025:
                    owner.LV11025();
                    return true;
                case 11026:
                    owner.LV11026();
                    return true;
                case 11027:
                    owner.LV11027();
                    return true;
                case 11028:
                    owner.LV11028();
                    return true;
                case 11029:
                    owner.LV11029();
                    return true;
                case 11030:
                    owner.LV11030();
                    return true;
                case 11031:
                    owner.LV11031();
                    return true;
                case 11032:
                    owner.LV11032();
                    return true;
                case 11033:
                    owner.LV11033();
                    return true;
                case 11034:
                    owner.LV11034();
                    return true;
                case 11035:
                    owner.LV11035();
                    return true;
                case 12001:
                    owner.LV12001();
                    return true;
                case 12002:
                    owner.LV12002();
                    return true;
                case 12003:
                    owner.LV12003();
                    return true;
                case 12004:
                    owner.LV12004();
                    return true;
                case 12005:
                    owner.LV12005();
                    return true;
                case 12006:
                    owner.LV12006();
                    return true;
                case 12007:
                    owner.LV12007();
                    return true;
                case 12008:
                    owner.LV12008();
                    return true;
                case 12009:
                    owner.LV12009();
                    return true;
                case 12010:
                    owner.LV12010();
                    return true;
                case 20001:
                    owner.LV20001();
                    return true;
                case 20002:
                    owner.LV20002();
                    return true;
                case 20003:
                    owner.LV20003();
                    return true;
                case 20004:
                    owner.LV20004();
                    return true;
                case 20005:
                    owner.LV20005();
                    return true;
                case 20006:
                    owner.LV20006();
                    return true;
                case 20007:
                    owner.LV20007();
                    return true;
                case 20008:
                    owner.LV20008();
                    return true;
                case 20009:
                    owner.LV20009();
                    return true;
                case 20010:
                    owner.LV20010();
                    return true;
                case 20011:
                    owner.LV20011();
                    return true;
                case 20012:
                    owner.LV20012();
                    return true;
                case 20013:
                    owner.LV20013();
                    return true;
                case 20014:
                    owner.LV20014();
                    return true;
                case 20015:
                    owner.LV20015();
                    return true;
                case 20016:
                    owner.LV20016();
                    return true;
                case 20017:
                    owner.LV20017();
                    return true;
                case 20018:
                    owner.LV20018();
                    return true;
                case 20019:
                    owner.LV20019();
                    return true;
                case 20020:
                    owner.LV20020();
                    return true;
                case 20021:
                    owner.LV20021();
                    return true;
                case 20022:
                    owner.LV20022();
                    return true;
                case 20023:
                    owner.LV20023();
                    return true;
                case 20024:
                    owner.LV20024();
                    return true;
                case 20025:
                    owner.LV20025();
                    return true;
                default:
                    return false;
            }
        }
    }

    public static int[] GetBuiltInLevelIds()
    {
        return BuiltInLevelMethodCatalog.GetSupportedIds();
    }
}
