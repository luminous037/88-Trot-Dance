using System.Data;
using System.IO;
using Mono.Data.Sqlite;
using UnityEngine;

public class database : MonoBehaviour
{
    void Start()
    {
        // DB 파일 경로
        string dbPath = Path.Combine(Application.persistentDataPath, "88trot.db");
        string connectionString = "URI=file:" + dbPath;
        Debug.Log("[DB] path = " + dbPath);

        using (IDbConnection conn = new SqliteConnection(connectionString))
        {
            conn.Open();

            // 외래키 활성화
            ExecNonQuery(conn, "PRAGMA foreign_keys = ON;");

            // 테이블 생성

            // Users
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS users (
                  user_id            INTEGER PRIMARY KEY AUTOINCREMENT,
                  user_name          TEXT NOT NULL,
                  user_profile       TEXT,
                  created_at         TEXT NOT NULL DEFAULT (datetime('now'))
                );
            ");

            // Motion log
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS motion_log (
                  motion_log_id      INTEGER PRIMARY KEY AUTOINCREMENT,
                  user_id            INTEGER NOT NULL,
                  created_at         TEXT NOT NULL DEFAULT (datetime('now')),
                  motion_score       REAL,
                  FOREIGN KEY (user_id) REFERENCES users(user_id) ON DELETE CASCADE
                );
            ");

            // Evaluation
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS evaluation (
                  evaluation_id      INTEGER PRIMARY KEY AUTOINCREMENT,
                  user_id            INTEGER NOT NULL,
                  created_at         TEXT NOT NULL DEFAULT (datetime('now')),
                  satisfaction       INTEGER NOT NULL CHECK (satisfaction IN (1,2,3)),
                  FOREIGN KEY (user_id) REFERENCES users(user_id) ON DELETE CASCADE
                );
            ");

            // Cognitive log
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS cognitive_log (
                  cognitive_log_id   INTEGER PRIMARY KEY AUTOINCREMENT,
                  session_id         INTEGER,
                  task_type          TEXT NOT NULL CHECK (task_type IN ('screen_click','object_count')),
                  response_time_ms   INTEGER,
                  accuracy           INTEGER CHECK (accuracy IN (0,1) OR accuracy IS NULL),
                  FOREIGN KEY (session_id) REFERENCES game_sessions(session_id) ON DELETE SET NULL
                );
            ");

            // Songs
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS songs (
                  song_id            INTEGER PRIMARY KEY AUTOINCREMENT,
                  title              TEXT NOT NULL,
                  duration_level     TEXT CHECK (duration_level IN ('1절만','2절만')),
                  thumbnail_path     TEXT,
                  difficulty_level   TEXT
                );
            ");

            // Game sessions
            ExecNonQuery(conn, @"
                CREATE TABLE IF NOT EXISTS game_sessions (
                  session_id               INTEGER PRIMARY KEY AUTOINCREMENT,
                  user_id                  INTEGER NOT NULL,
                  song_id                  INTEGER NOT NULL,

                  difficulty_level         TEXT,
                  duration_level           TEXT CHECK (duration_level IN ('1절만','2절만')),

                  planned_duration_minutes INTEGER,
                  actual_duration_minutes  REAL,

                  start_time               TEXT,
                  end_time                 TEXT,

                  completion_status        TEXT CHECK (completion_status IN ('completed','paused','quit')),
                  quit_reason              TEXT CHECK (quit_reason IN ('tired','difficult','technical','other') OR quit_reason IS NULL),
                  quit_time_percent        REAL,

                  total_score              INTEGER,
                  max_possible_score       INTEGER,
                  final_percentage         REAL,

                  perfect_count            INTEGER,
                  good_count               INTEGER,
                  miss_count               INTEGER,

                  FOREIGN KEY (user_id) REFERENCES users(user_id) ON DELETE CASCADE,
                  FOREIGN KEY (song_id) REFERENCES songs(song_id) ON DELETE RESTRICT
                );
            ");

            // 인덱스들
            ExecNonQuery(conn, @"CREATE INDEX IF NOT EXISTS idx_motion_user   ON motion_log(user_id);");
            ExecNonQuery(conn, @"CREATE INDEX IF NOT EXISTS idx_eval_user     ON evaluation(user_id);");
            ExecNonQuery(conn, @"CREATE INDEX IF NOT EXISTS idx_cog_session   ON cognitive_log(session_id);");
            ExecNonQuery(conn, @"CREATE INDEX IF NOT EXISTS idx_session_user  ON game_sessions(user_id);");
            ExecNonQuery(conn, @"CREATE INDEX IF NOT EXISTS idx_session_song  ON game_sessions(song_id);");
        }

        Debug.Log("[DB] initialization finished");
    }

    // 공통 실행 함수
    private void ExecNonQuery(IDbConnection conn, string sql)
    {
        using (IDbCommand cmd = conn.CreateCommand())
        {
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
    }
}
