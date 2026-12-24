using System.IO;
using System.Linq;
using DinoFight.Audio;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Items;
using DinoFight.Stage;
using DinoFight.Vfx;
using UnityEditor;
using UnityEngine;

namespace DinoFight.EditorTools
{
    /// <summary>Crea las fichas de juego: ataques, dinosaurios, objetos, sonido, dificultad y escenarios.</summary>
    internal static class DataBuilder
    {
        private const string Dir = ProjectPaths.Data;

        public static readonly string[] StageScenes = { "Stage_Jungle", "Stage_Volcano", "Stage_Glacier" };

        public static AudioChannel Channel => AssetKit.LoadOrCreate<AudioChannel>(Dir + "/Audio/AudioChannel.asset");
        public static SoundBank Bank => AssetKit.LoadOrCreate<SoundBank>(Dir + "/Audio/SoundBank.asset");
        public static GameSettings Settings => AssetKit.LoadOrCreate<GameSettings>(Dir + "/GameSettings.asset");
        public static MatchSession Session => AssetKit.LoadOrCreate<MatchSession>(Dir + "/MatchSession.asset");
        public static ItemRules ItemRules => AssetKit.LoadOrCreate<ItemRules>(Dir + "/ItemRules.asset");
        public static GameCatalog Catalog => AssetKit.LoadOrCreate<GameCatalog>(Dir + "/GameCatalog.asset");

        public static void Run()
        {
            BuildAudio();
            FighterDefinition[] fighters = BuildFighters();
            CpuProfile[] profiles = BuildCpuProfiles();
            StageDefinition[] stages = BuildStages();
            _ = Settings;
            AssetKit.Wire(Catalog, ("fighters", fighters), ("stages", stages), ("cpuProfiles", profiles.Take(3)), ("trainingProfile", profiles[3]));
            AssetKit.Wire(Session, ("catalog", Catalog), ("stocks", 3), ("timeLimit", 180f));
        }

        // ---------------------------------------------------------------- dinosaurios

        private static FighterDefinition[] BuildFighters() => new[]
        {
            Fighter("doux", "DOUX", "EL EQUILIBRADO", "#6cb8e8", new FighterAttributes
                { runSpeed = 5.2f, sprintMultiplier = 1.4f, jumpSpeed = 11f, airJumps = 1, dashSpeed = 13.5f, weight = 1.03f, power = 1.04f, maxGuard = 105 }, WaterShot, "CHORRO JURÁSICO", "BOLA DE AGUA QUE LEVANTA AL RIVAL"),
            Fighter("mort", "MORT", "MANDÍBULA DE HIERRO", "#f0706a", new FighterAttributes
                { runSpeed = 4.4f, sprintMultiplier = 1.35f, jumpSpeed = 10.3f, airJumps = 1, dashSpeed = 12f, weight = 1.05f, power = 1.06f, maxGuard = 95 }, IronJaw, "CEPO DE HIERRO", "EMBISTE SIN QUE NADA LO FRENE"),
            Fighter("tard", "TARD", "EL MURO DORADO", "#ffc860", new FighterAttributes
                { runSpeed = 4.6f, sprintMultiplier = 1.35f, jumpSpeed = 10.6f, airJumps = 1, dashSpeed = 12.5f, weight = 1.13f, power = 0.93f, maxGuard = 140 }, Earthquake, "TERREMOTO", "ONDAS DE ROCA A AMBOS LADOS"),
            Fighter("vita", "VITA", "RELÁMPAGO VERDE", "#a8d850", new FighterAttributes
                { runSpeed = 6.3f, sprintMultiplier = 1.45f, jumpSpeed = 11.8f, airJumps = 2, dashSpeed = 15f, weight = 0.92f, power = 1.02f, maxGuard = 85 }, BoltDash, "CARRERA RAYO", "ATACA DE NUEVO PARA UNA SEGUNDA CARRERA"),
            Fighter("cole", "COLE", "EL RASTREADOR", "#ad90ff", new FighterAttributes
                { runSpeed = 5.5f, sprintMultiplier = 1.4f, jumpSpeed = 11.3f, airJumps = 1, dashSpeed = 13.5f, weight = 0.98f, power = 1.02f, maxGuard = 95 }, BoneThrow, "BUMERÁN DE HUESO", "GOLPEA A LA IDA Y A LA VUELTA"),
            Fighter("kira", "KIRA", "LA VOZ DE LA SELVA", "#f07cf0", new FighterAttributes
                { runSpeed = 5.2f, sprintMultiplier = 1.4f, jumpSpeed = 11.6f, airJumps = 1, dashSpeed = 13.5f, weight = 0.98f, power = 0.95f, maxGuard = 105 }, Roar, "RUGIDO SÓNICO", "APARTA A TODOS LOS QUE TE RODEAN"),
            Fighter("kuro", "KURO", "COLMILLO NOCTURNO", "#a9b0c8", new FighterAttributes
                { runSpeed = 5.8f, sprintMultiplier = 1.42f, jumpSpeed = 11.3f, airJumps = 1, dashSpeed = 14.2f, weight = 0.92f, power = 1.1f, maxGuard = 80 }, ShadowStep, "PASO SOMBRÍO", "APARECE A LA ESPALDA DEL RIVAL"),
            Fighter("mono", "MONO", "ESPÍRITU DEL HIELO", "#dfe8f4", new FighterAttributes
                { runSpeed = 4.8f, sprintMultiplier = 1.36f, jumpSpeed = 10.7f, airJumps = 1, dashSpeed = 12.6f, weight = 1.12f, power = 1.03f, maxGuard = 120 }, FrostBreath, "ALIENTO GLACIAL", "CONGELA Y DEJA AL RIVAL A TU MERCED")
        };

        private static FighterDefinition Fighter(string id, string name, string epithet, string color, FighterAttributes attributes,
            AttackDefinition special, string specialName, string specialHint)
        {
            ColorUtility.TryParseHtmlString(color, out Color theme);
            var definition = AssetKit.LoadOrCreate<FighterDefinition>($"{Dir}/Fighters/{id}.asset");
            return AssetKit.Wire(definition,
                ("displayName", name), ("epithet", epithet), ("description", ""), ("themeColor", theme),
                ("clips", AssetKit.Load<SpriteClipSet>($"{Dir}/Fighters/{id}_clips.asset")),
                ("attributes", attributes),
                ("moveset", new (string, object)[]
                {
                    ("neutral", Bite), ("side", Kick), ("up", Uppercut), ("down", TailSweep),
                    ("air", AirSpin), ("airSide", AirKick), ("airDown", Stomp), ("dash", DashStrike), ("special", special)
                }), ("specialName", specialName), ("specialHint", specialHint));
        }

        // Cadena básica: mordisco, mordisco y patada. Los dos primeros apenas empujan para que entre el tercero.
        private static AttackDefinition Bite => Attack("Bite", FighterClip.Bite, false, 0.06f, 0.08f, 0.13f, new Vector2(0.62f, 0.55f), new Vector2(0.9f, 0.75f),
            4, 10, new Vector2(2f, 1.6f), 0.35f, 0.3f, Vector2.zero, false, false, 0.04f, 0.2f, SoundCue.Swing, SoundCue.HitLight, followUp: SecondBite);
        private static AttackDefinition SecondBite => Attack("SecondBite", FighterClip.Bite, false, 0.05f, 0.08f, 0.15f, new Vector2(0.66f, 0.55f), new Vector2(1f, 0.8f),
            4, 10, new Vector2(2.2f, 1.6f), 0.35f, 0.32f, new Vector2(2.6f, 0), false, false, 0.05f, 0.25f, SoundCue.Swing, SoundCue.HitLight, followUp: ChainKick);
        private static AttackDefinition ChainKick => Attack("ChainKick", FighterClip.Kick, false, 0.08f, 0.1f, 0.22f, new Vector2(0.7f, 0.5f), new Vector2(1.05f, 0.85f),
            6, 16, new Vector2(5f, 5f), 1f, 0.32f, new Vector2(3f, 0), false, false, 0.08f, 0.45f, SoundCue.SwingHeavy, SoundCue.HitHeavy);

        // Iniciadores: levantan al rival lo justo para seguir en el aire.
        private static AttackDefinition TailSweep => Attack("TailSweep", FighterClip.Airspin, true, 0.07f, 0.15f, 0.17f, new Vector2(0.2f, 0.3f), new Vector2(1.6f, 0.6f),
            6, 14, new Vector2(0.9f, 8f), 0.6f, 0.46f, Vector2.zero, false, false, 0.06f, 0.3f, SoundCue.Swing, SoundCue.HitLight);
        // Hereda la mecánica original: embestir lanza al rival hacia arriba.
        private static AttackDefinition DashStrike => Attack("DashStrike", FighterClip.Run, true, 0.02f, 0.18f, 0.2f, new Vector2(0.45f, 0.45f), new Vector2(1f, 0.85f),
            7, 18, new Vector2(2.4f, 8.2f), 0.8f, 0.44f, Vector2.zero, false, false, 0.07f, 0.45f, SoundCue.SwingHeavy, SoundCue.HitHeavy);
        private static AttackDefinition AirSpin => Attack("AirSpin", FighterClip.Airspin, true, 0.05f, 0.24f, 0.1f, new Vector2(0.1f, 0.5f), new Vector2(1.5f, 1.15f),
            6, 12, new Vector2(2.4f, 6.4f), 0.5f, 0.4f, Vector2.zero, false, false, 0.05f, 0.3f, SoundCue.Swing, SoundCue.HitLight);

        // Remates: el empuje crece mucho con el porcentaje.
        private static AttackDefinition Kick => Attack("Kick", FighterClip.Kick, false, 0.13f, 0.1f, 0.22f, new Vector2(0.65f, 0.4f), new Vector2(0.95f, 0.75f),
            12, 24, new Vector2(7f, 4.4f), 1.35f, 0.34f, new Vector2(3f, 0), false, false, 0.08f, 0.5f, SoundCue.SwingHeavy, SoundCue.HitHeavy);
        private static AttackDefinition AirKick => Attack("AirKick", FighterClip.Kick, false, 0.09f, 0.12f, 0.16f, new Vector2(0.6f, 0.35f), new Vector2(1.15f, 1.15f),
            10, 20, new Vector2(6.4f, 4f), 1.3f, 0.32f, Vector2.zero, false, false, 0.08f, 0.45f, SoundCue.SwingHeavy, SoundCue.HitHeavy);
        private static AttackDefinition Uppercut => Attack("Uppercut", FighterClip.Uppercut, false, 0.05f, 0.2f, 0.2f, new Vector2(0.38f, 0.75f), new Vector2(1.15f, 1.5f),
            9, 18, new Vector2(1.6f, 9f), 1.45f, 0.36f, new Vector2(1f, 9.5f), true, false, 0.07f, 0.4f, SoundCue.SwingHeavy, SoundCue.HitLight);
        private static AttackDefinition Stomp => Attack("Stomp", FighterClip.Stomp, false, 0.16f, 0.2f, 0.18f, new Vector2(0f, 0.15f), new Vector2(1.05f, 0.9f),
            11, 26, new Vector2(2.6f, 8f), 0.9f, 0.42f, new Vector2(0, 4f), true, true, 0.09f, 0.55f, SoundCue.SwingHeavy, SoundCue.HitHeavy, spike: true);

        // Especiales: uno por dinosaurio, acorde con sus atributos.
        private static AttackDefinition WaterShot => AssetKit.Wire(
            Attack("WaterShot", FighterClip.Bite, false, 0.14f, 0.08f, 0.22f, Vector2.zero, Vector2.zero,
                8, 16, new Vector2(2.2f, 8.4f), 0.6f, 0.5f, Vector2.zero, false, false, 0.06f, 0.4f, SoundCue.SpecialWater, SoundCue.HitLight),
            ("projectile", PrefabBuilder.Component<Projectile>(PrefabBuilder.WaterPath)), ("projectileOffset", new Vector2(0.7f, 0.6f)),
            ("cooldown", 3f), ("usefulRange", new Vector2(1.2f, 7f)), ("castEffect", VfxId.Splash));
        private static AttackDefinition IronJaw => AssetKit.Wire(
            Attack("IronJaw", FighterClip.Bite, false, 0.16f, 0.16f, 0.3f, new Vector2(0.7f, 0.5f), new Vector2(1.4f, 1.1f),
                13, 45, new Vector2(8f, 5f), 1.15f, 0.4f, Vector2.zero, false, false, 0.12f, 0.75f, SoundCue.SpecialBite, SoundCue.HitHeavy),
            ("activeVelocity", new Vector2(9f, 0f)), ("armored", true), ("cooldown", 6f), ("usefulRange", new Vector2(0f, 2.2f)), ("castEffect", VfxId.Fangs));
        private static AttackDefinition Earthquake => AssetKit.Wire(
            Attack("Earthquake", FighterClip.Stomp, false, 0.16f, 0.14f, 0.3f, new Vector2(0f, 0.3f), new Vector2(1.8f, 0.9f),
                8, 24, new Vector2(1.8f, 8.8f), 0.75f, 0.5f, Vector2.zero, false, true, 0.1f, 0.7f, SoundCue.SpecialQuake, SoundCue.HitHeavy),
            ("projectile", PrefabBuilder.Component<Projectile>(PrefabBuilder.QuakePath)), ("projectileOffset", new Vector2(0.9f, 0.4f)), ("bothSides", true), ("radial", true),
            ("cooldown", 6f), ("usefulRange", new Vector2(0f, 3.4f)), ("castEffect", VfxId.Rubble));
        // Dos carreras: la segunda se pide volviendo a pulsar atacar y es la que lanza.
        private static AttackDefinition BoltDash => Bolt("BoltDash", 0.26f, new Vector2(9f, 3.2f), 0.12f, BoltReturn);
        private static AttackDefinition BoltReturn => Bolt("BoltReturn", 0.16f, new Vector2(8f, 5f), 0.5f, null);

        private static AttackDefinition Bolt(string name, float recovery, Vector2 knockback, float growth, AttackDefinition next) => AssetKit.Wire(
            Attack(name, FighterClip.Run, true, 0.05f, 0.27f, recovery, new Vector2(0.2f, 0.5f), new Vector2(1.4f, 1f),
                2.6f, 5, knockback, growth, 0.36f, Vector2.zero, false, false, 0.03f, 0.25f, SoundCue.SpecialBolt, SoundCue.HitLight, followUp: next),
            ("activeVelocity", new Vector2(13f, 0f)), ("hitInterval", 0.08f), ("invulnerable", true),
            ("cooldown", 4f), ("usefulRange", new Vector2(0.4f, 3.8f)), ("castEffect", VfxId.Bolt));
        private static AttackDefinition BoneThrow => AssetKit.Wire(
            Attack("BoneThrow", FighterClip.Kick, false, 0.13f, 0.08f, 0.2f, Vector2.zero, Vector2.zero,
                6, 12, new Vector2(2.4f, 6.4f), 0.5f, 0.46f, Vector2.zero, false, false, 0.05f, 0.35f, SoundCue.SpecialBone, SoundCue.HitLight),
            ("projectile", PrefabBuilder.Component<Projectile>(PrefabBuilder.BonePath)), ("projectileOffset", new Vector2(0.7f, 0.55f)),
            ("cooldown", 4f), ("usefulRange", new Vector2(0.8f, 5f)), ("castEffect", VfxId.JumpRing));
        private static AttackDefinition Roar => AssetKit.Wire(
            Attack("Roar", FighterClip.Bite, false, 0.14f, 0.14f, 0.28f, new Vector2(0f, 0.5f), new Vector2(3.4f, 2.6f),
                9, 26, new Vector2(5.4f, 7f), 1.05f, 0.44f, new Vector2(0f, 3f), true, false, 0.08f, 0.6f, SoundCue.SpecialRoar, SoundCue.HitHeavy),
            ("radial", true), ("cooldown", 4.5f), ("usefulRange", new Vector2(0f, 1.7f)), ("castEffect", VfxId.Roar));
        private static AttackDefinition ShadowStep => AssetKit.Wire(
            Attack("ShadowStep", FighterClip.Bite, false, 0.15f, 0.1f, 0.26f, new Vector2(0.55f, 0.5f), new Vector2(1.3f, 1.1f),
                12, 22, new Vector2(6.4f, 5f), 1.2f, 0.36f, Vector2.zero, false, false, 0.1f, 0.55f, SoundCue.SpecialShadow, SoundCue.HitHeavy),
            ("ambushRange", 5f), ("invulnerable", true), ("cooldown", 5f), ("usefulRange", new Vector2(0.8f, 4.5f)), ("castEffect", VfxId.Shadow));
        private static AttackDefinition FrostBreath => AssetKit.Wire(
            Attack("FrostBreath", FighterClip.Bite, false, 0.14f, 0.2f, 0.2f, new Vector2(1.05f, 0.5f), new Vector2(1.9f, 1f),
                6, 20, Vector2.zero, 0f, 0.4f, Vector2.zero, false, false, 0.07f, 0.35f, SoundCue.SpecialFrost, SoundCue.IceBreak),
            ("freeze", 0.9f), ("cooldown", 5f), ("usefulRange", new Vector2(0.2f, 2f)), ("castEffect", VfxId.FrostBreath));

        private static AttackDefinition Attack(string name, FighterClip clip, bool loop, float startup, float active, float recovery, Vector2 center, Vector2 size,
            float damage, float guardDamage, Vector2 knockback, float growth, float hitstun, Vector2 self, bool vertical, bool untilLanding,
            float hitStop, float shake, SoundCue swing, SoundCue hit, bool spike = false, AttackDefinition followUp = null)
        {
            var attack = AssetKit.LoadOrCreate<AttackDefinition>($"{Dir}/Attacks/{name}.asset");
            return AssetKit.Wire(attack, ("clip", clip), ("loopClip", loop), ("startup", startup), ("active", active), ("recovery", recovery),
                ("hitboxCenter", center), ("hitboxSize", size), ("damage", damage), ("guardDamage", guardDamage), ("knockback", knockback),
                ("knockbackGrowth", growth), ("hitstun", hitstun), ("selfVelocity", self), ("overrideVertical", vertical),
                ("activeUntilLanding", untilLanding), ("hitStop", hitStop), ("shake", shake), ("swingCue", swing), ("hitCue", hit),
                ("spike", spike), ("followUp", followUp));
        }

        // ---------------------------------------------------------------- dificultad, escenarios, objetos

        private static CpuProfile[] BuildCpuProfiles() => new[]
        {
            Cpu("Easy", "CRÍA", 0.55f, 0.25f, 0.12f, 0.15f, 0.12f, false), Cpu("Normal", "CAZADOR", 0.28f, 0.55f, 0.4f, 0.45f, 0.5f, false),
            Cpu("Hard", "DEPREDADOR", 0.13f, 0.85f, 0.7f, 0.8f, 0.9f, false), Cpu("Training", "MUÑECO", 1f, 0f, 0f, 0f, 0f, true)
        };

        private static CpuProfile Cpu(string id, string name, float reaction, float aggression, float guard, float mobility, float combo, bool passive) =>
            AssetKit.Wire(AssetKit.LoadOrCreate<CpuProfile>($"{Dir}/Cpu/{id}.asset"), ("displayName", name), ("reactionTime", reaction),
                ("aggression", aggression), ("guardChance", guard), ("mobility", mobility), ("comboSkill", combo), ("passive", passive));

        private static StageDefinition[] BuildStages() => new[]
        {
            Stage(0, "VALLE JURÁSICO", "UNA PLATAFORMA CRUZA EL CLARO", MusicTrack.Jungle),
            Stage(1, "CORAZÓN DE LAVA", "CUIDADO CON LOS METEORITOS", MusicTrack.Volcano),
            Stage(2, "ERA DE HIELO", "EL SUELO RESBALA Y CAEN CARÁMBANOS", MusicTrack.Glacier)
        };

        private static StageDefinition Stage(int index, string name, string hint, MusicTrack music)
        {
            var stage = AssetKit.LoadOrCreate<StageDefinition>($"{Dir}/Stages/{StageScenes[index]}.asset");
            return AssetKit.Wire(stage, ("displayName", name), ("hint", hint), ("sceneName", StageScenes[index]), ("music", music));
        }

        /// <summary>Los objetos usan prefabs propios, así que se crean después de ellos.</summary>
        public static void BuildItems()
        {
            StatModifier Change(System.Func<StatModifier, StatModifier> edit) => edit(StatModifier.Identity);
            var items = new ItemEffect[]
            {
                Item<HealEffect>("Meat", "meat", "CHULETÓN", "QUITA 30% DE DAÑO", "#8fff7a", SoundCue.Heal, false, 4f, ("amount", 30f)),
                Item<StatEffect>("Chili", "chili", "FRUTA DE FUEGO", "TE HACE GIGANTE: MÁS FUERZA Y MÁS PESO", "#ff9a3c", SoundCue.PowerUp, false, 2f, ("duration", 9f),
                    ("modifier", Change(m => { m.power = 1.4f; m.jump = 1.05f; m.scale = 1.5f; m.weight = 1.4f; return m; }))),
                Item<StatEffect>("Mushroom", "mushroom", "SETA PIGMEA", "¡TRAMPA! ENCOGE Y DEBILITA A QUIEN LA COME", "#c070ff", SoundCue.PowerDown, true, 2f, ("duration", 7f),
                    ("modifier", Change(m => { m.power = 0.7f; m.speed = 0.72f; m.jump = 0.88f; m.scale = 0.68f; m.weight = 0.8f; return m; }))),
                Item<InvulnerabilityEffect>("Amber", "amber", "ÁMBAR ETERNO", "NADA TE HACE DAÑO DURANTE UNOS SEGUNDOS", "#ffe070", SoundCue.Pickup, false, 1f, ("duration", 5f)),
                Item<StatEffect>("Fern", "fern", "HELECHO VELOZ", "CORRES Y SALTAS MUCHO MÁS", "#9cf060", SoundCue.PowerUp, false, 2f, ("duration", 9f),
                    ("modifier", Change(m => { m.speed = 1.4f; m.jump = 1.12f; return m; }))),
                Item<StatEffect>("Feather", "feather", "PLUMA ANCESTRAL", "PLANEAS Y GANAS DOS SALTOS EN EL AIRE", "#6cf0d0", SoundCue.PowerUp, false, 2f, ("duration", 10f),
                    ("modifier", Change(m => { m.gravity = 0.62f; m.extraAirJumps = 2; return m; }))),
                Item<StatEffect>("Shell", "shell", "CAPARAZÓN", "LOS GOLPES DUELEN PERO NO TE MUEVEN", "#a8d860", SoundCue.GuardUp, false, 1.5f, ("duration", 6f),
                    ("modifier", Change(m => { m.armored = true; m.speed = 0.85f; return m; }))),
                Item<StatEffect>("Fang", "fang", "COLMILLO TÓTEM", "TU ESPECIAL SE RECARGA CUATRO VECES ANTES", "#ffd0a0", SoundCue.PowerUp, false, 2f, ("duration", 12f),
                    ("modifier", Change(m => { m.specialRate = 4f; return m; }))),
                Item<OrbitingBonesEffect>("Bone", "bone", "HUESOS DANZANTES", "GIRAN A TU ALREDEDOR Y GOLPEAN", "#fff1d0", SoundCue.Pickup, false, 1.5f, ("duration", 7f),
                    ("bonesPrefab", PrefabBuilder.Component<OrbitingBones>(PrefabBuilder.BonesPath))),
                Item<FreezeEffect>("Frost", "frost", "SOPLO GLACIAL", "CONGELA A LOS RIVALES CERCANOS", "#9ce8ff", SoundCue.Freeze, false, 1.5f, ("radius", 5f), ("duration", 1.5f)),
                Item<BombEffect>("Bomb", "bomb", "HUEVO VOLCÁNICO", "REVIENTA AL MOMENTO. ¡ALÉJATE TÚ TAMBIÉN!", "#ff6a3c", SoundCue.Fuse, false, 2f,
                    ("bombPrefab", PrefabBuilder.Component<TimedBomb>(PrefabBuilder.BombPath))),
                Item<MeteorShowerEffect>("Meteor", "meteor", "LLUVIA DE METEORITOS", "LA EXTINCIÓN CAE SOBRE TUS RIVALES", "#ff8a50", SoundCue.SpecialQuake, false, 1f,
                    ("meteorPrefab", PrefabBuilder.Component<FallingHazard>(PrefabBuilder.MeteorPath)))
            };
            AssetKit.Wire(ItemRules, ("items", items));
        }

        private static ItemEffect Item<T>(string id, string icon, string name, string description, string color, SoundCue cue, bool harmful, float weight,
            params (string, object)[] extra) where T : ItemEffect
        {
            ColorUtility.TryParseHtmlString(color, out Color glow);
            var effect = AssetKit.LoadOrCreate<T>($"{Dir}/Items/{id}.asset");
            AssetKit.Wire(effect, ("icon", AssetKit.Load<Sprite>($"{ProjectPaths.Art}/Items/{icon}.png")), ("displayName", name), ("description", description),
                ("glow", glow), ("cue", cue), ("harmful", harmful), ("weight", weight));
            return AssetKit.Wire(effect, extra);
        }

        // ---------------------------------------------------------------- sonido

        private static void BuildAudio()
        {
            string sfx = ProjectPaths.Audio + "/Sfx", music = ProjectPaths.Audio + "/Music";
            foreach (string file in Directory.GetFiles(music, "*.wav")) ImportClip(file, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis);
            foreach (string file in Directory.GetFiles(sfx, "*.wav")) ImportClip(file, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM);

            var cues = System.Enum.GetValues(typeof(SoundCue)).Cast<SoundCue>().Where(cue => cue != SoundCue.None).Select(cue => new (string, object)[]
            {
                ("cue", cue), ("volume", 1f), ("pitchJitter", cue is >= SoundCue.Jump and <= SoundCue.Hatch ? 0.05f : 0f),
                ("variants", Directory.GetFiles(sfx, ToSnakeCase(cue.ToString()) + "_0*.wav").OrderBy(f => f).Select(f => AssetKit.Load<AudioClip>(f.Replace('\\', '/'))).ToArray())
            }).ToArray();
            var tracks = new[] { MusicTrack.Menu, MusicTrack.Jungle, MusicTrack.Volcano, MusicTrack.Glacier, MusicTrack.Results, MusicTrack.Title }.Select(track => new (string, object)[]
            {
                ("track", track), ("volume", 0.5f), ("loop", true), ("clip", AssetKit.Load<AudioClip>($"{music}/{track.ToString().ToLowerInvariant()}.wav"))
            }).ToArray();
            AssetKit.Wire(Bank, ("cues", cues), ("music", tracks));
            _ = Channel;
        }

        private static void ImportClip(string file, AudioClipLoadType loadType, AudioCompressionFormat format)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType == loadType && settings.compressionFormat == format) return;
            settings.loadType = loadType;
            settings.compressionFormat = format;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static string ToSnakeCase(string name) =>
            string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
    }
}
