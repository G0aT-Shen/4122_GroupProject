using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Levels
{
    public sealed partial class DrownedPortCampaign
    {
        private CampaignEncounterTransition _transition;
        private Vector2[] _waveSpawnPositions;
        public CampaignEncounterTransition EncounterTransition => _transition;
        public bool EncounterPending => _transition != null && _transition.Pending;
        public bool EncounterCombatActive => ActiveEnemyCount > 0 || (_transition != null && _transition.WavePending);
        public bool ExitReady => SanRecoveryVisit || (RoomCleared && (_transition == null || _transition.ExitReady));

        private void CancelCurrentEncounter()
        {
            // A San-collapse visit keeps its disabled room and its transition for a later return.
            if (_transition != null && _transition.gameObject == _roomInstance) _transition.Cancel();
            _transition = null; _waveSpawnPositions = null;
        }
        private void InstallEncounterTransition()
        {
            var exits = new List<Vector2>();
            if (_room.doors != null)
                foreach (var door in _room.doors)
                    if (IsNavigationDoor(door) && door.screenEdgePx != null) exits.Add(ToWorld(door.screenEdgePx));
            _transition = CampaignEncounterTransition.Install(this, _roomInstance, exits);
            if (RoomCleared || SanRecoveryVisit) _transition.RestoreUnlocked();
        }
        internal void RefreshEncounterControls() => RefreshControls();

        private void SpawnWave()
        {
            if (_victory || _health.IsDead || _transition == null || _transition.Pending || _wave >= TotalWaves) return;
            int wave = _wave + 1;
            var room = _roomInstance;
            string node = _currentNodeId;
            bool boss = CurrentRoom == "boss", eliteRoom = CurrentRoom == "elite";
            int count = _encounter.Waves[wave - 1];
            var positions = new Vector2[count];
            var authoredPoints = new Vector2[count];
            var previews = new CampaignEncounterTransition.Spawn[count];
            Physics2D.SyncTransforms();
            for (int i = 0; i < count; i++)
            {
                bool elite = eliteRoom && wave == 1 && i == 0;
                var marker = boss ? _room.markers.bishop : elite ? _room.markers.elite :
                    _room.markers.enemies[_encounter.SpawnMarker(wave, i, _room.markers.enemies.Length)];
                float multiplier = boss ? 2 : elite ? 1.45f : 1;
                authoredPoints[i] = ToWorld(marker.screenFootPx);
                positions[i] = ChooseSpawnPoint(authoredPoints[i], SpawnRadius(multiplier), positions, i);
                previews[i] = new CampaignEncounterTransition.Spawn(positions[i], boss ? bishopSprite : elite ? keeperSprite : drownedSprite,
                    enemyTemplate.transform.localScale * multiplier, elite || boss);
            }
            bool Current() => isActiveAndEnabled && !_health.IsDead && !_victory && _roomInstance == room && _currentNodeId == node;
            bool Safe()
            {
                if (!Current()) return false;
                for (int i = 0; i < positions.Length; i++)
                    if (!SpawnPointClear(positions[i], SpawnRadius(boss ? 2 : previews[i].Elite ? 1.45f : 1), positions, i)) return false;
                return true;
            }
            CampaignEncounterTransition.Spawn[] Replan()
            {
                if (!Current()) return null;
                var candidates = new Vector2[count];
                var replacement = new CampaignEncounterTransition.Spawn[count];
                for (int i=0;i<count;i++)
                {
                    float radius=SpawnRadius(boss?2:previews[i].Elite?1.45f:1);
                    candidates[i]=ChooseSpawnPoint(authoredPoints[i],radius,candidates,i);
                    if(!SpawnPointClear(candidates[i],radius,candidates,i))
                    { ShowNotice("安全出生点暂不可用，移开后将重新预告",2);return null; }
                    replacement[i]=new CampaignEncounterTransition.Spawn(candidates[i],previews[i].Sprite,previews[i].Scale,previews[i].Elite);
                }
                Array.Copy(candidates,positions,count);previews=replacement;
                return replacement;
            }
            _transition.BeginWave(previews, wave == 1, () =>
            {
                if (!Current()) return;
                _wave = wave;
                Say(boss ? "潮蚀主教苏醒了" : _encounter.Name + " · 第 " + _wave + "/" + TotalWaves + " 波", 2.2f);
            }, () =>
            {
                if (!Current()) return;
                _wave = wave; _waveSpawnPositions = positions;
                try { SpawnWaveImmediate(); }
                finally { _waveSpawnPositions = null; }
            }, Safe, Replan);
            RefreshControls();
        }

        private float SpawnRadius(float multiplier)
        {
            var collider = enemyTemplate.GetComponent<CircleCollider2D>();
            return collider != null ? collider.radius * Mathf.Max(Mathf.Abs(enemyTemplate.transform.localScale.x),
                Mathf.Abs(enemyTemplate.transform.localScale.y)) * multiplier : .35f * multiplier;
        }
        private bool PlayerClearOf(Vector2 point, float radius)
        {
            var collider = player.GetComponent<CircleCollider2D>();
            float playerRadius = collider != null ? collider.radius * Mathf.Max(Mathf.Abs(player.transform.lossyScale.x),
                Mathf.Abs(player.transform.lossyScale.y)) : .35f;
            return Vector2.Distance(point, player.transform.position) >= radius + playerRadius + .3f;
        }
        private Vector2 ChooseSpawnPoint(Vector2 authored, float radius, Vector2[] reserved, int used)
        {
            bool Clear(Vector2 candidate) => SpawnPointClear(candidate,radius,reserved,used);
            if (Clear(authored)) return authored;
            // Authoring and seed still select the same marker. Reserve a nearby clear foot point
            // before displaying its warning; never move that point silently during emergence.
            for (int ring = 1; ring <= 64; ring++)
                for (int sector = 0; sector < 16; sector++)
                {
                    float angle = sector * Mathf.PI / 8;
                    var candidate = authored + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * .5f);
                    if (Clear(candidate)) return candidate;
                }
            // Fail closed: Safe rechecks geometry as well as occupancy. Replan retries before
            // restarting a complete warning, so this fallback can never commit an illegal body.
            return authored;
        }
        private bool SpawnPointClear(Vector2 candidate,float radius,Vector2[] reserved,int used)
        {
            var navigation=_roomInstance.GetComponent<RoomNavigation2D>();
            if(!PlayerClearOf(candidate,radius)||(navigation!=null?!navigation.IsWalkable(candidate,radius):!InsideLegacyFloor(candidate,radius)))return false;
            foreach(var obstacle in Physics2D.OverlapCircleAll(candidate,radius))
                if(!obstacle.isTrigger&&obstacle.transform.IsChildOf(_roomInstance.transform)&&obstacle.GetComponentInParent<Whisper.Core.Health>()==null)return false;
            float largestReservedRadius=Mathf.Max(radius,SpawnRadius(CurrentRoom=="boss"?2:CurrentRoom=="elite"?1.45f:1));
            for(int i=0;i<used;i++)if(Vector2.Distance(candidate,reserved[i])<radius+largestReservedRadius+.15f)return false;
            return true;
        }
        private bool InsideLegacyFloor(Vector2 point, float radius)
        {
            if (_room.walkablePolygonPx != null && _room.walkablePolygonPx.Length >= 3)
            {
                bool inside = false;
                for (int i=0,j=_room.walkablePolygonPx.Length-1;i<_room.walkablePolygonPx.Length;j=i++)
                {
                    var a=ToWorld(_room.walkablePolygonPx[i]); var b=ToWorld(_room.walkablePolygonPx[j]);
                    if ((a.y>point.y)!=(b.y>point.y) && point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
                }
                return inside;
            }
            float size=_room.logicalSize[0], halfX=size-.35f, halfY=size*.5f-.25f;
            float centerY=(_room.canvasPx[1]*.5f-(_room.originPx[1]+size*8))/16;
            return Mathf.Abs(point.x)/halfX+Mathf.Abs(point.y-centerY)/halfY <= 1-radius/Mathf.Min(halfX,halfY);
        }
        private void BeginEncounterClear()
        {
            if (_transition == null) { PrepareBlessingReward(); return; }
            var room = _roomInstance;
            string node = _currentNodeId;
            _transition.BeginClear(() =>
            {
                if (isActiveAndEnabled && !_health.IsDead && _roomInstance == room && _currentNodeId == node && ActiveEnemyCount == 0)
                    PrepareBlessingReward();
            });
        }
    }
}
