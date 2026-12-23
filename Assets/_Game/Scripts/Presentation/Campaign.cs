using UnityEngine;

namespace BlockyTidy
{
    public sealed class Campaign
    {
        static readonly string[] Rooms={"FirstSteps","Stacks","Bedroom","PottingBench","Toadstools","Harvest","BrewRoom","Crossroads","NightShift","MasterCrafter"};
        public static int Count=>Rooms.Length;
        const string Key="BlockyTidy.Campaign.v1";
#if UNITY_EDITOR
        public static string TestKey;
        readonly string saveKey=TestKey ?? Key;
#else
        readonly string saveKey=Key;
#endif
        public int Index { get; private set; }
        public bool Last => Index==Rooms.Length-1;
        public string Title=>$"LEVEL {Index+1} / {Rooms.Length}";
        public TextAsset File=>Resources.Load<TextAsset>(Rooms[Index]);

        public Campaign() => Index=Mathf.Clamp(PlayerPrefs.GetInt(saveKey,0),0,Rooms.Length-1);

        public void Complete()
        {
            PlayerPrefs.SetInt(saveKey,Index+1);
            PlayerPrefs.Save();
        }

        public void Advance()
        {
            Index=(Index+1)%Rooms.Length;
            PlayerPrefs.SetInt(saveKey,Index);
            PlayerPrefs.Save();
        }
    }
}
