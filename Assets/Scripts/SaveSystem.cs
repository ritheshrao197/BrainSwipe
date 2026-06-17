using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using BrainSwipe.Core;

namespace BrainSwipe.Managers
{
    /// <summary>
    /// Local-first save with a periodic batched sync. Profile deltas flush on a timer
    /// rather than per-answer, to avoid the Firebase write-volume cost risk flagged in
    /// the Risk Register. Requires the Newtonsoft Json Unity package, since Unity's
    /// built-in JsonUtility can't serialize the Dictionary in PlayerProfile.SkillScores.
    /// </summary>
    public class SaveSystem
    {
        private const float SYNC_INTERVAL_SECONDS = 25f;
        private readonly string _localPath;
        private float _timeSinceLastSync;
        private bool _dirty;

        public SaveSystem()
        {
            _localPath = Path.Combine(Application.persistentDataPath, "profile.json");
        }

        public PlayerProfile LoadLocal()
        {
            if (!File.Exists(_localPath)) return null;
            var json = File.ReadAllText(_localPath);
            return JsonConvert.DeserializeObject<PlayerProfile>(json);
        }

        public void SaveLocal(PlayerProfile profile)
        {
            var json = JsonConvert.SerializeObject(profile);
            File.WriteAllText(_localPath, json);
            _dirty = true;
        }

        /// Call from a MonoBehaviour Update (see Bootstrap) or a coroutine tick.
        public void Tick(float deltaTime, PlayerProfile profile)
        {
            if (!_dirty) return;

            _timeSinceLastSync += deltaTime;
            if (_timeSinceLastSync >= SYNC_INTERVAL_SECONDS)
            {
                SyncToFirestore(profile);
                _timeSinceLastSync = 0f;
                _dirty = false;
            }
        }

        private void SyncToFirestore(PlayerProfile profile)
        {
            // Currency and skill fields are intentionally NOT written here. Those only
            // ever change via the validateAnswer / submitRankedScore Cloud Functions
            // (Admin SDK), so a modified client can't grant itself unlimited XP/coins -
            // see firestore.rules. This call is for non-sensitive fields only
            // (displayName, ownedThemes, etc). Wire in the actual Firebase Unity SDK call
            // once it's imported into the project, e.g.:
            //
            // FirebaseFirestore.DefaultInstance.Collection("profiles").Document(profile.Uid)
            //     .Set(new Dictionary<string, object> {
            //         { "displayName", profile.DisplayName },
            //         { "ownedThemes", profile.OwnedThemes }
            //     }, SetOptions.MergeAll);
        }
    }
}
