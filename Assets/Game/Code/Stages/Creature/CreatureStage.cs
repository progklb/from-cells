using UnityEngine;

namespace LongMemory
{
    /// <summary>The second chapter. For now this only shows the world and the body, for review.</summary>
    public sealed class CreatureStage : Stage
    {
        WorldField _field;
        CreatureRig _rig;
        Bursts _bursts;
        Transform _life;
        Vector3 _pos, _facing = Vector3.forward;
        float _time;

        protected override void OnBegin()
        {
            Ctx.Rig.Perspective(50f);
            Ctx.Visuals.SetFogRange(70f, 190f);
            Ctx.Hud.ShowVitals(true);
            Ctx.Hud.SetStage(2, "The Shore", "Your line walks out of the sea. The species you met in the pool have changed too.");

            _field = new WorldField(Session.Rng.Next());
            Scenery.Build(transform, _field, 7);
            Scenery.BuildVoid(transform, -9f);
            _bursts = Bursts.Create(transform);
            _life = new GameObject("Life").transform;
            _life.SetParent(transform, false);
            _pos = _field.FindShore() + Vector3.forward * 6f;
            _rig = CreatureRig.Create(_life, Session.Player, _field, 1f, _pos, _facing);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            Session.Climate.Tick(dt);
            Ctx.Rig.Camera.backgroundColor = Ctx.Visuals.CurrentLand().Fog;
            _facing = Quaternion.Euler(0f, Mathf.Sin(_time * 0.5f) * 60f * dt, 0f) * _facing;
            _pos += _facing * (3f * dt);
            _rig.Drive(_pos, _facing, 3f, 0f, dt);
            Vector3 mid = _rig.Sample(0.5f).Center;
            Quaternion rot = Quaternion.Euler(28f, _time * 12f, 0f);
            Ctx.Rig.Pose(mid - rot * Vector3.forward * 9f, rot);
        }
    }
}
