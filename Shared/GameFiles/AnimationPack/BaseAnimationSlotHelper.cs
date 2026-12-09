using System.Text;
using Shared.Core.PackFiles;
using Shared.Core.PackFiles.Utility;
using Shared.Core.Settings;
using Shared.EmbeddedResources;

namespace Shared.GameFormats.AnimationPack
{
    public class BaseAnimationSlotHelper
    {
        public List<AnimationSlotType> Values { get; private set; }

        public BaseAnimationSlotHelper(Game game)
        {
            switch (game)
            {
                case Game.Warhammer2:
                    Load("Resources.AnimationSlots.Warhammer2AnimationSlots.txt");
                    break;

                case Game.Warhammer3:
                    Load("Resources.AnimationSlots.Warhammer3AnimationSlots_patch9.txt");
                    break;

                case Game.Troy:
                    Load("Resources.AnimationSlots.TroyAnimationSlots.txt");
                    break;

                case Game.ThreeKingdoms:
                    Load("Resources.AnimationSlots.3kAnimationSlots.txt");
                    break;

                default:
                    Load("Resources.AnimationSlots.Warhammer2AnimationSlots.txt");
                    break;
            }
        }

        public AnimationSlotType TryGetFromId(int id)
        {
            if (id >= 0 && id < Values.Count)
                return Values[id];
            return null;
        }

        public AnimationSlotType GetfromValue(string value)
        {
            var upperStr = value.ToUpper();
            return Values.FirstOrDefault(x => x.Value == upperStr);
        }

        public AnimationSlotType GetMatchingRiderAnimation(string value)
        {
            var riderAnim = "RIDER_" + value;
            return Values.FirstOrDefault(x => x.Value == riderAnim);
        }


        void Load(string resourcePath)
        {
            Values = new();
            var strings = ResourceLoader.LoadStringArray(resourcePath);
            for (var i = 0; i < strings.Length; i++)
                Values.Add(new AnimationSlotType(i, strings[i].Trim()));
        }

        public void ExportAnimationDebugList(IPackFileService pfs, string outputName)
        {
            var data = new Dictionary<string, List<string>>();
            var indexList = new Dictionary<string, int>();
            foreach (var slot in Values)
                data[slot.Value] = new List<string>();

            var animPacks = PackFileServiceUtility.GetAllAnimPacks(pfs);
            foreach (var animPack in animPacks)
            {
                var animPackFile = AnimationPackSerializer.Load(animPack, pfs);
                var fragments = animPackFile.GetGenericAnimationSets();

                foreach (var fragment in fragments)
                {
                    foreach (var entry in fragment.Entries)
                    {
                        if (data.ContainsKey(entry.SlotName) == false)
                            data[entry.SlotName] = new List<string>();

                        var fileName = Path.GetFileNameWithoutExtension(entry.AnimationFile);
                        data[entry.SlotName].Add(fileName);
                        indexList[entry.SlotName] = entry.SlotIndex;
                    }
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"sep=|");
            sb.AppendLine($"SlotName|SlotIndex|Files");
            foreach (var row in data)
            {
                var files = string.Join(", ", row.Value.Distinct());
                var slotId = indexList.ContainsKey(row.Key) ? indexList[row.Key].ToString() : "";
                sb.AppendLine($"{row.Key.PadRight(45, ' ')}\t|{slotId.PadRight(5)}| {files}");
            }
            File.WriteAllText($"C:\\temp\\{outputName}.csv", sb.ToString());
        }
    }

    public static class AnimationSlotTypeHelperWh3
    {
        static BaseAnimationSlotHelper Instance;
        public static List<AnimationSlotType> Values { get { Create(); return Instance.Values; } }

        static public AnimationSlotType GetFromId(int id)
        {
            Create();
            return Values[id];
        }

        static public AnimationSlotType GetfromValue(string value)
        {
            Create();
            var upperStr = value.ToUpper();
            return Values.FirstOrDefault(x => x.Value == upperStr);
        }

        static public AnimationSlotType GetMatchingRiderAnimation(string value)
        {
            var riderAnim = "RIDER_" + value;
            return Values.FirstOrDefault(x => x.Value == riderAnim);
        }

        static void Create()
        {
            if (Instance == null)
                Instance = new BaseAnimationSlotHelper(Game.Warhammer3);
        }

        public static BaseAnimationSlotHelper GetInstance()
        {
            Create();
            return Instance;
        }
    }
    public static class AnimationSlotTypeHelper3k
    {
        public static BaseAnimationSlotHelper Instance;
        public static List<AnimationSlotType> Values { get { Create(); return Instance.Values; } }

        static public AnimationSlotType GetFromId(int id)
        {
            Create();
            return Values[id];
        }

        static public AnimationSlotType GetfromValue(string value)
        {
            Create();
            var upperStr = value.ToUpper();
            return Values.FirstOrDefault(x => x.Value == upperStr);
        }

        static public AnimationSlotType GetMatchingRiderAnimation(string value)
        {
            var riderAnim = "RIDER_" + value;
            return Values.FirstOrDefault(x => x.Value == riderAnim);
        }

        static void Create()
        {
            if (Instance == null)
                Instance = new BaseAnimationSlotHelper(Game.ThreeKingdoms);
        }

        public static BaseAnimationSlotHelper GetInstance()
        {
            Create();
            return Instance;
        }
    }
    public static class AnimationSlotTypeHelperTroy
    {
        public static BaseAnimationSlotHelper Instance;
        public static List<AnimationSlotType> Values { get { Create(); return Instance.Values; } }

        static public AnimationSlotType GetFromId(int id)
        {
            Create();
            return Values[id];
        }

        static public AnimationSlotType GetfromValue(string value)
        {
            Create();
            var upperStr = value.ToUpper();
            return Values.FirstOrDefault(x => x.Value == upperStr);
        }

        static public AnimationSlotType GetMatchingRiderAnimation(string value)
        {
            var riderAnim = "RIDER_" + value;
            return Values.FirstOrDefault(x => x.Value == riderAnim);
        }

        static void Create()
        {
            if (Instance == null)
                Instance = new BaseAnimationSlotHelper(Game.Troy);
        }

        public static BaseAnimationSlotHelper GetInstance()
        {
            Create();
            return Instance;
        }
    }
    public static class DefaultAnimationSlotTypeHelper
    {
        static BaseAnimationSlotHelper Instance;
        public static List<AnimationSlotType> Values { get { Create(); return Instance.Values; } }

        static public AnimationSlotType GetFromId(int id)
        {
            Create();
            return Values[id];
        }

        static public AnimationSlotType GetfromValue(string value)
        {
            Create();
            var upperStr = value.ToUpper();
            return Values.FirstOrDefault(x => x.Value == upperStr);
        }

        static public AnimationSlotType GetMatchingRiderAnimation(string value)
        {
            var riderAnim = "RIDER_" + value;
            return Values.FirstOrDefault(x => x.Value == riderAnim);
        }

        static void Create()
        {
            if (Instance == null)
                Instance = new BaseAnimationSlotHelper(Game.Warhammer2);
        }

        public static BaseAnimationSlotHelper GetInstance()
        {
            Create();
            return Instance;
        }
    }
}

