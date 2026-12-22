using System;
using System.IO;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>플레이어 저장 데이터. JSON 한 파일로 저장한다.</summary>
    [Serializable]
    public class PlayerSave
    {
        public int version = 1;
        public string name = "모험가";
        public string classId = "warrior";
        public string jobId = "";
        public int level = 1;
        public long exp;
        public int hp, mp;
        /// <summary>STR·DEX·INT·LUK 에 나눠 준 포인트. 남은 포인트는 레벨로 계산한다.</summary>
        public int apStr, apDex, apInt, apLuk;
        /// <summary>스킬 슬롯별로 올린 횟수. 남은 스킬 포인트는 레벨로 계산한다.</summary>
        public int[] skillUps = new int[0];
        public long meso;
        /// <summary>저장한 맵 id(forest, plateau). 비어 있으면 지금 맵에서 이어받는다.</summary>
        public string mapId = "";
        public float posX, posY, posZ;
    }

    public static class SaveSystem
    {
        /// <summary>테스트에서 경로를 바꿀 수 있다.</summary>
        public static string PathOverride;

        public static string FilePath =>
            PathOverride ?? Path.Combine(Application.persistentDataPath, "player_save.json");

        public static bool Exists() => File.Exists(FilePath);

        /// <summary>임시 파일에 쓴 뒤 교체해, 쓰는 도중 꺼져도 기존 저장이 남게 한다.</summary>
        public static void Save(PlayerSave data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }

        /// <summary>저장이 없거나 깨졌으면 null.</summary>
        public static PlayerSave Load()
        {
            if (!Exists()) return null;
            try { return JsonUtility.FromJson<PlayerSave>(File.ReadAllText(FilePath)); }
            catch (Exception e) { Debug.LogWarning("저장 파일을 읽지 못했습니다: " + e.Message); return null; }
        }
    }
}
