using System.IO;
using UnityEngine;
using Mono.Data.Sqlite;
using System.Data;

public class testdb : MonoBehaviour
{
    void Start()
    {
        // DB 경로 지정
        string dbname = "/test.db";
        string connectionString = "URI=file:" + Application.persistentDataPath + dbname;

        // using으로 자동 정리
        using (IDbConnection dbConnection = new SqliteConnection(connectionString))
        {
            dbConnection.Open();

            // 테이블 생성
            using (IDbCommand createCmd = dbConnection.CreateCommand())
            {
                createCmd.CommandText =
                @"CREATE TABLE IF NOT EXISTS user (
                        userid INTEGER PRIMARY KEY,
                        username TEXT,
                        userprofile TEXT,
                        createdat TEXT
                    );";
                createCmd.ExecuteNonQuery();
            }
            Debug.Log("Table 'user' is ready");
        }

        Debug.Log("DB connection closed");
    }

    void Update()
    {

    }
}
