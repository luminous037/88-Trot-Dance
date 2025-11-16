using UnityEngine;
using System.Collections.Generic;
using System.Data;
using Mono.Data.Sqlite;
using System.IO;

[System.Serializable]
public class ProfileData
{
    public int user_id;
    public string user_name;
    public string user_profile; // 이미지 키나 경로
}

public class ProfileManager : MonoBehaviour
{
    public static ProfileManager Instance;

    private string dbPath;
    private string connectionString;
    public List<ProfileData> profiles = new();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeDatabase();
            LoadProfiles();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeDatabase()
    {
        dbPath = Path.Combine(Application.persistentDataPath, "88trot.db");
        connectionString = "URI=file:" + dbPath;

        if (!File.Exists(dbPath))
        {
            Debug.LogError($"DB 파일을 찾을 수 없습니다: {dbPath}");
        }
        else
        {
            Debug.Log($"SQLite 연결 성공: {dbPath}");
        }
    }

    public void AddProfile(string name, string imageKey)
    {
        using (var conn = new SqliteConnection(connectionString))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"INSERT INTO users (user_name, user_profile) 
                                    VALUES (@name, @profile)";
                cmd.Parameters.Add(new SqliteParameter("@name", name));
                cmd.Parameters.Add(new SqliteParameter("@profile", imageKey));
                cmd.ExecuteNonQuery();
            }
            conn.Close();
        }
        Debug.Log($"SQLite: 프로필 추가됨 → {name} / {imageKey}");
        LoadProfiles(); // 즉시 갱신
    }

    public void LoadProfiles()
    {
        profiles.Clear();

        using (var conn = new SqliteConnection(connectionString))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT user_id, user_name, user_profile FROM users";
                using (IDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        profiles.Add(new ProfileData
                        {
                            user_id = reader.GetInt32(0),
                            user_name = reader.GetString(1),
                            user_profile = reader.IsDBNull(2) ? "" : reader.GetString(2)
                        });
                    }
                }
            }
            conn.Close();
        }

        Debug.Log($"SQLite: {profiles.Count}개의 사용자 불러옴");
    }

    public Sprite GetProfileSprite(string imageKey)
    {
        if (string.IsNullOrEmpty(imageKey)) return null;
        return Resources.Load<Sprite>($"Profiles/{imageKey}");
    }
}
