using UnityEngine;

namespace Crownfall
{
    /// <summary>The moving parts of a unit model, so UnitAnimator can swing legs and arms.</summary>
    public class UnitRig
    {
        public Transform Body;                 // bobs up and down while walking
        public Transform LeftLeg, RightLeg;
        public Transform LeftArm, RightArm;    // RightArm holds the weapon and does the attack swing
        public Transform[] FrontLegs, BackLegs; // horse legs (knights only)
    }

    /// <summary>
    /// Builds every model in the game from low-poly pieces.
    ///
    /// Want real 3D models instead? Make a prefab with one of these names and put it in
    /// Assets/Resources/CrownfallModels/ : Peasant, Spearman, Archer, Knight, Keep, Barracks,
    /// Stable, Watchtower, GoldMine, Tree. It will be used instead of the built-in model.
    /// Any material with "TeamColor" in its name gets painted in the owner's house colour.
    /// </summary>
    public static class Models
    {
        // Palette
        static readonly Color Skin = new Color(0.93f, 0.76f, 0.6f);
        static readonly Color Leather = new Color(0.45f, 0.3f, 0.18f);
        static readonly Color DarkWood = new Color(0.32f, 0.21f, 0.12f);
        static readonly Color Wood = new Color(0.55f, 0.38f, 0.22f);
        static readonly Color Steel = new Color(0.72f, 0.74f, 0.78f);
        static readonly Color Stone = new Color(0.66f, 0.64f, 0.6f);
        static readonly Color DarkStone = new Color(0.48f, 0.47f, 0.45f);
        static readonly Color Plaster = new Color(0.9f, 0.85f, 0.72f);
        static readonly Color Straw = new Color(0.9f, 0.78f, 0.35f);
        static readonly Color Cloth = new Color(0.5f, 0.42f, 0.32f);
        static readonly Color GoldColor = new Color(1f, 0.8f, 0.15f);
        static readonly Color Window = new Color(0.12f, 0.1f, 0.1f);

        static Mesh Box => LowPoly.Box;

        static GameObject P(Mesh m, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default) =>
            LowPoly.Part(m, parent, pos, scale, c, euler);

        // ---------- Custom prefab override ----------

        static bool TryCustom(string name, Transform parent, Color team)
        {
            var prefab = Resources.Load<GameObject>("CrownfallModels/" + name);
            if (prefab == null) return false;
            var go = Object.Instantiate(prefab, parent, false);
            foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                foreach (var m in mats) if (m.name.Contains("TeamColor")) m.color = team;
                r.materials = mats;
            }
            return true;
        }

        // ---------- Units ----------

        /// <summary>Builds a unit's model under "root". Returns its rig (or null for a custom prefab).</summary>
        public static UnitRig BuildUnit(UnitType type, Color team, Transform root)
        {
            if (TryCustom(type.ToString(), root, team)) return null;
            switch (type)
            {
                case UnitType.Peasant: return Peasant(root, team);
                case UnitType.Spearman: return Spearman(root, team);
                case UnitType.Archer: return Archer(root, team);
                case UnitType.Lord: return Lord(root, team);
                default: return Knight(root, team);
            }
        }

        /// <summary>A little low-poly person: legs, tunic, head and swinging arms.</summary>
        static UnitRig Humanoid(Transform root, Color tunic, Color legs, float y = 0f, bool seated = false)
        {
            var rig = new UnitRig();
            rig.Body = LowPoly.Pivot(root, new Vector3(0, y, 0), "Body");
            var body = rig.Body;

            if (!seated)
            {
                rig.LeftLeg = LowPoly.Pivot(body, new Vector3(-0.12f, 0.8f, 0), "LeftLeg");
                rig.RightLeg = LowPoly.Pivot(body, new Vector3(0.12f, 0.8f, 0), "RightLeg");
                P(Box, rig.LeftLeg, new Vector3(0, -0.4f, 0), new Vector3(0.17f, 0.8f, 0.2f), legs);
                P(Box, rig.RightLeg, new Vector3(0, -0.4f, 0), new Vector3(0.17f, 0.8f, 0.2f), legs);
                P(Box, rig.LeftLeg, new Vector3(0, -0.76f, 0.05f), new Vector3(0.19f, 0.1f, 0.28f), Leather);  // boots
                P(Box, rig.RightLeg, new Vector3(0, -0.76f, 0.05f), new Vector3(0.19f, 0.1f, 0.28f), Leather);
            }
            else
            {
                // Legs hanging down either side of a horse
                P(Box, body, new Vector3(-0.32f, 0.55f, 0.1f), new Vector3(0.16f, 0.6f, 0.2f), legs, new Vector3(0, 0, -12));
                P(Box, body, new Vector3(0.32f, 0.55f, 0.1f), new Vector3(0.16f, 0.6f, 0.2f), legs, new Vector3(0, 0, 12));
            }

            P(LowPoly.Prism(6, 0.78f), body, new Vector3(0, 0.75f, 0), new Vector3(0.56f, 0.68f, 0.42f), tunic);            // tunic
            P(Box, body, new Vector3(0, 0.84f, 0), new Vector3(0.5f, 0.07f, 0.38f), Leather);                               // belt
            P(LowPoly.Prism(6), body, new Vector3(0, 1.42f, 0), new Vector3(0.16f, 0.1f, 0.16f), Skin);                     // neck
            P(LowPoly.Ico, body, new Vector3(0, 1.66f, 0), Vector3.one * 0.36f, Skin);                                      // head

            rig.LeftArm = LowPoly.Pivot(body, new Vector3(-0.32f, 1.36f, 0), "LeftArm");
            rig.RightArm = LowPoly.Pivot(body, new Vector3(0.32f, 1.36f, 0), "RightArm");
            var sleeve = Shapes.Darker(tunic, 0.85f);
            P(Box, rig.LeftArm, new Vector3(0, -0.28f, 0), new Vector3(0.13f, 0.56f, 0.15f), sleeve);
            P(Box, rig.RightArm, new Vector3(0, -0.28f, 0), new Vector3(0.13f, 0.56f, 0.15f), sleeve);
            P(LowPoly.Ico, rig.LeftArm, new Vector3(0, -0.6f, 0), Vector3.one * 0.13f, Skin);
            P(LowPoly.Ico, rig.RightArm, new Vector3(0, -0.6f, 0), Vector3.one * 0.13f, Skin);
            return rig;
        }

        static UnitRig Peasant(Transform root, Color team)
        {
            var rig = Humanoid(root, Color.Lerp(Cloth, team, 0.35f), Cloth);
            P(LowPoly.Cone(8), rig.Body, new Vector3(0, 1.78f, 0), new Vector3(0.7f, 0.22f, 0.7f), Straw);                 // straw hat
            P(Box, rig.Body, new Vector3(0, 1.0f, 0), new Vector3(0.58f, 0.12f, 0.44f), team);                               // house sash
            // Axe in the right hand
            P(Box, rig.RightArm, new Vector3(0, -0.62f, 0.25f), new Vector3(0.05f, 0.05f, 0.7f), Wood);
            P(Box, rig.RightArm, new Vector3(0, -0.56f, 0.55f), new Vector3(0.04f, 0.2f, 0.14f), Steel);
            return rig;
        }

        static UnitRig Spearman(Transform root, Color team)
        {
            var rig = Humanoid(root, team, DarkStone);
            P(Box, rig.Body, new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.4f, 0.4f), Steel);                                // breastplate
            P(LowPoly.Prism(8, 0.6f), rig.Body, new Vector3(0, 1.72f, 0), new Vector3(0.42f, 0.28f, 0.42f), Steel);          // helmet
            P(LowPoly.Cone(8), rig.Body, new Vector3(0, 2.0f, 0), new Vector3(0.12f, 0.2f, 0.12f), Steel);                   // helmet spike
            // Spear, held upright and forward
            var spear = LowPoly.Pivot(rig.RightArm, new Vector3(0, -0.6f, 0.05f), "Spear");
            spear.localRotation = Quaternion.Euler(20f, 0f, 0f);
            P(Box, spear, new Vector3(0, 0.5f, 0), new Vector3(0.05f, 2.2f, 0.05f), Wood);
            P(LowPoly.Cone(4), spear, new Vector3(0, 1.6f, 0), new Vector3(0.12f, 0.35f, 0.12f), Steel);
            // Shield on the left arm, painted in house colours
            P(Box, rig.LeftArm, new Vector3(-0.1f, -0.35f, 0.12f), new Vector3(0.07f, 0.72f, 0.56f), team);
            P(Box, rig.LeftArm, new Vector3(-0.14f, -0.35f, 0.12f), new Vector3(0.02f, 0.72f, 0.12f), Steel);
            P(Box, rig.LeftArm, new Vector3(-0.14f, -0.3f, 0.12f), new Vector3(0.02f, 0.12f, 0.56f), Steel);
            return rig;
        }

        static UnitRig Archer(Transform root, Color team)
        {
            var hood = new Color(0.25f, 0.38f, 0.2f);
            var rig = Humanoid(root, team, Leather);
            P(LowPoly.Cone(6), rig.Body, new Vector3(0, 1.7f, -0.02f), new Vector3(0.48f, 0.5f, 0.48f), hood);               // hood
            P(Box, rig.Body, new Vector3(0, 1.2f, 0), new Vector3(0.6f, 0.18f, 0.46f), hood);                                // cape collar
            // Quiver on the back
            P(LowPoly.Prism(6), rig.Body, new Vector3(0.12f, 0.9f, -0.26f), new Vector3(0.18f, 0.6f, 0.18f), Leather, new Vector3(-12, 0, 15));
            for (int i = 0; i < 3; i++)
                P(Box, rig.Body, new Vector3(0.05f + i * 0.05f, 1.52f, -0.32f), new Vector3(0.03f, 0.12f, 0.03f), Color.white);
            // Bow in the left hand: three pieces that make a curve
            var bow = LowPoly.Pivot(rig.LeftArm, new Vector3(0, -0.6f, 0.12f), "Bow");
            P(Box, bow, Vector3.zero, new Vector3(0.05f, 0.5f, 0.05f), Wood);
            P(Box, bow, new Vector3(0, 0.42f, -0.08f), new Vector3(0.05f, 0.42f, 0.05f), Wood, new Vector3(-25, 0, 0));
            P(Box, bow, new Vector3(0, -0.42f, -0.08f), new Vector3(0.05f, 0.42f, 0.05f), Wood, new Vector3(25, 0, 0));
            P(Box, bow, new Vector3(0, 0, -0.17f), new Vector3(0.01f, 1.2f, 0.01f), Color.white);                          // string
            return rig;
        }

        static UnitRig Knight(Transform root, Color team)
        {
            var horseColor = new Color(0.42f, 0.28f, 0.17f);
            var mane = new Color(0.18f, 0.12f, 0.08f);

            // Horse
            var horse = LowPoly.Pivot(root, Vector3.zero, "Horse");
            P(Box, horse, new Vector3(0, 1.05f, 0), new Vector3(0.62f, 0.62f, 1.55f), horseColor);                           // body
            P(Box, horse, new Vector3(0, 0.92f, 0), new Vector3(0.7f, 0.55f, 1.35f), team);                                  // caparison (house cloth)
            P(Box, horse, new Vector3(0, 1.55f, 0.82f), new Vector3(0.32f, 0.75f, 0.35f), horseColor, new Vector3(30, 0, 0));  // neck
            P(Box, horse, new Vector3(0, 1.85f, 1.12f), new Vector3(0.28f, 0.3f, 0.55f), horseColor, new Vector3(20, 0, 0));   // head
            P(Box, horse, new Vector3(0, 1.75f, 0.72f), new Vector3(0.1f, 0.55f, 0.3f), mane, new Vector3(30, 0, 0));          // mane
            P(Box, horse, new Vector3(0, 1.0f, -0.85f), new Vector3(0.1f, 0.55f, 0.12f), mane, new Vector3(-25, 0, 0));        // tail

            var rig = new UnitRig
            {
                FrontLegs = new Transform[2],
                BackLegs = new Transform[2],
            };
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.2f : 0.2f;
                rig.FrontLegs[i] = LowPoly.Pivot(horse, new Vector3(x, 0.8f, 0.6f), "FrontLeg");
                rig.BackLegs[i] = LowPoly.Pivot(horse, new Vector3(x, 0.8f, -0.6f), "BackLeg");
                P(Box, rig.FrontLegs[i], new Vector3(0, -0.4f, 0), new Vector3(0.15f, 0.8f, 0.17f), horseColor);
                P(Box, rig.BackLegs[i], new Vector3(0, -0.4f, 0), new Vector3(0.15f, 0.8f, 0.17f), horseColor);
                P(Box, rig.FrontLegs[i], new Vector3(0, -0.78f, 0), new Vector3(0.17f, 0.08f, 0.19f), mane);
                P(Box, rig.BackLegs[i], new Vector3(0, -0.78f, 0), new Vector3(0.17f, 0.08f, 0.19f), mane);
            }

            // Rider
            var rider = Humanoid(root, team, Steel, 0.8f, seated: true);
            rig.Body = rider.Body;
            rig.LeftArm = rider.LeftArm;
            rig.RightArm = rider.RightArm;
            P(Box, rider.Body, new Vector3(0, 1.15f, 0), new Vector3(0.5f, 0.4f, 0.4f), Steel);                              // armour
            P(LowPoly.Prism(8), rider.Body, new Vector3(0, 1.5f, 0), new Vector3(0.42f, 0.38f, 0.42f), Steel);               // great helm
            P(Box, rider.Body, new Vector3(0, 1.72f, 0.2f), new Vector3(0.3f, 0.04f, 0.04f), Window);                        // visor slit
            P(Box, rider.Body, new Vector3(0, 1.95f, 0), new Vector3(0.05f, 0.2f, 0.3f), team);                              // plume
            // Lance with a pennant
            var lance = LowPoly.Pivot(rider.RightArm, new Vector3(0, -0.55f, 0), "Lance");
            lance.localRotation = Quaternion.Euler(70f, 0f, 0f);
            P(LowPoly.Prism(6, 0.3f), lance, new Vector3(0, -0.6f, 0), new Vector3(0.12f, 2.6f, 0.12f), Wood);
            P(Box, lance, new Vector3(0, 1.75f, 0.12f), new Vector3(0.02f, 0.3f, 0.25f), team);
            return rig;
        }

        /// <summary>The house's Lord: a knight on a pale horse, with a golden crown and a long cape.</summary>
        static UnitRig Lord(Transform root, Color team)
        {
            var rig = Knight(root, team);
            var horse = root.Find("Horse");
            if (horse != null)
                foreach (var r in horse.GetComponentsInChildren<MeshRenderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.color == new Color(0.42f, 0.28f, 0.17f))
                        r.sharedMaterial = LowPoly.Mat(new Color(0.88f, 0.86f, 0.8f));                                       // pale horse
            P(LowPoly.Prism(8), rig.Body, new Vector3(0, 1.86f, 0), new Vector3(0.48f, 0.12f, 0.48f), GoldColor);           // crown band
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                P(LowPoly.Cone(4), rig.Body, new Vector3(Mathf.Sin(a) * 0.2f, 1.98f, Mathf.Cos(a) * 0.2f), new Vector3(0.09f, 0.16f, 0.09f), GoldColor);
            }
            P(Box, rig.Body, new Vector3(0, 0.95f, -0.3f), new Vector3(0.62f, 1.0f, 0.06f), Shapes.Darker(team, 0.8f), new Vector3(-12, 0, 0)); // cape
            return rig;
        }

        // ---------- Buildings ----------

        public static void BuildBuilding(BuildingType type, Color team, Transform root)
        {
            if (TryCustom(type.ToString(), root, team)) return;
            switch (type)
            {
                case BuildingType.Keep: Keep(root, team); break;
                case BuildingType.Barracks: Barracks(root, team); break;
                case BuildingType.Stable: Stable(root, team); break;
                case BuildingType.Farm: Farm(root, team); break;
                case BuildingType.Blacksmith: Blacksmith(root, team); break;
                case BuildingType.Wall: Wall(root, team); break;
                case BuildingType.Gate: Gate(root, team); break;
                default: Watchtower(root, team); break;
            }
        }

        /// <summary>A row of battlements ("merlons") around the top of a square wall.</summary>
        static void Battlements(Transform root, float halfX, float halfZ, float y, float size, Color c)
        {
            float step = size * 2f;
            for (float x = -halfX; x <= halfX + 0.01f; x += step)
            {
                P(Box, root, new Vector3(x, y, halfZ), Vector3.one * size, c);
                P(Box, root, new Vector3(x, y, -halfZ), Vector3.one * size, c);
            }
            for (float z = -halfZ + step; z < halfZ - 0.01f; z += step)
            {
                P(Box, root, new Vector3(halfX, y, z), Vector3.one * size, c);
                P(Box, root, new Vector3(-halfX, y, z), Vector3.one * size, c);
            }
        }

        static void Flag(Transform root, Vector3 basePos, float poleHeight, Color team)
        {
            P(Box, root, basePos + new Vector3(0, poleHeight * 0.5f, 0), new Vector3(0.07f, poleHeight, 0.07f), DarkWood);
            P(Box, root, basePos + new Vector3(0.38f, poleHeight - 0.3f, 0), new Vector3(0.7f, 0.45f, 0.03f), team);
            P(Box, root, basePos + new Vector3(0.38f, poleHeight - 0.3f, 0), new Vector3(0.18f, 0.18f, 0.04f), GoldColor);   // emblem
        }

        static void Keep(Transform root, Color team)
        {
            var roof = Shapes.Darker(team, 0.8f);
            P(Box, root, new Vector3(0, 0.15f, 0), new Vector3(6.4f, 0.3f, 6.4f), DarkStone);                                // plinth
            P(Box, root, new Vector3(0, 1.7f, 0), new Vector3(5f, 3f, 5f), Stone);                                            // curtain walls
            Battlements(root, 2.3f, 2.3f, 3.4f, 0.42f, Stone);
            foreach (var c in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            {
                var p = new Vector3(c.x * 2.55f, 0.2f, c.y * 2.55f);
                P(LowPoly.Prism(8), root, p, new Vector3(1.5f, 4.1f, 1.5f), Stone);                                          // corner tower
                P(LowPoly.Cone(8), root, p + new Vector3(0, 4.1f, 0), new Vector3(1.8f, 1.6f, 1.8f), roof);                   // conical roof
                P(Box, root, p + new Vector3(0, 2.6f, 0.76f * Mathf.Sign(c.y)), new Vector3(0.18f, 0.45f, 0.06f), Window);     // arrow slit
            }
            // Central great tower
            P(Box, root, new Vector3(0, 4.6f, 0), new Vector3(2.6f, 2.8f, 2.6f), Color.Lerp(Stone, Color.white, 0.12f));
            Battlements(root, 1.15f, 1.15f, 6.2f, 0.36f, Stone);
            P(Box, root, new Vector3(0, 4.8f, 1.31f), new Vector3(0.4f, 0.7f, 0.05f), Window);
            P(Box, root, new Vector3(1.31f, 4.8f, 0), new Vector3(0.05f, 0.7f, 0.4f), Window);
            Flag(root, new Vector3(0, 6.0f, 0), 2.2f, team);
            // Gate
            P(Box, root, new Vector3(0, 0.95f, 2.52f), new Vector3(1.4f, 1.7f, 0.12f), DarkWood);
            P(Box, root, new Vector3(0, 1.95f, 2.55f), new Vector3(1.7f, 0.3f, 0.12f), DarkStone);
            P(Box, root, new Vector3(0, 2.6f, 2.53f), new Vector3(1.0f, 0.8f, 0.04f), team);                                 // banner over gate
        }

        static void Barracks(Transform root, Color team)
        {
            var roof = Shapes.Darker(team, 0.65f);
            P(Box, root, new Vector3(0, 0.2f, 0), new Vector3(5.2f, 0.4f, 4.2f), DarkStone);                                 // foundation
            P(Box, root, new Vector3(0, 1.4f, 0), new Vector3(4.8f, 2.0f, 3.8f), Plaster);                                   // walls
            // Timber frame
            foreach (float x in new[] { -2.4f, -0.8f, 0.8f, 2.4f })
            {
                P(Box, root, new Vector3(x, 1.4f, 1.92f), new Vector3(0.16f, 2.0f, 0.06f), DarkWood);
                P(Box, root, new Vector3(x, 1.4f, -1.92f), new Vector3(0.16f, 2.0f, 0.06f), DarkWood);
            }
            P(Box, root, new Vector3(0, 2.35f, 1.92f), new Vector3(4.9f, 0.14f, 0.07f), DarkWood);
            P(Box, root, new Vector3(0, 2.35f, -1.92f), new Vector3(4.9f, 0.14f, 0.07f), DarkWood);
            P(LowPoly.Gable, root, new Vector3(0, 2.4f, 0), new Vector3(4.3f, 1.6f, 5.4f), roof, new Vector3(0, 90, 0));      // roof
            P(Box, root, new Vector3(0, 0.95f, 1.94f), new Vector3(0.9f, 1.3f, 0.08f), DarkWood);                            // door
            P(Box, root, new Vector3(-1.6f, 1.6f, 1.94f), new Vector3(0.5f, 0.5f, 0.06f), Window);
            P(Box, root, new Vector3(1.6f, 1.6f, 1.94f), new Vector3(0.5f, 0.5f, 0.06f), Window);
            P(Box, root, new Vector3(0, 2.0f, 1.97f), new Vector3(0.7f, 0.5f, 0.03f), team);                                 // banner
            // Weapon rack with spears
            P(Box, root, new Vector3(2.9f, 0.6f, 1.2f), new Vector3(0.12f, 0.12f, 1.4f), DarkWood);
            for (int i = 0; i < 4; i++)
            {
                P(Box, root, new Vector3(2.95f, 0.9f, 0.6f + i * 0.4f), new Vector3(0.04f, 1.8f, 0.04f), Wood, new Vector3(0, 0, -10));
                P(LowPoly.Cone(4), root, new Vector3(2.8f, 1.8f, 0.6f + i * 0.4f), new Vector3(0.1f, 0.22f, 0.1f), Steel, new Vector3(0, 0, -10));
            }
        }

        static void Stable(Transform root, Color team)
        {
            var roof = Shapes.Darker(team, 0.6f);
            P(Box, root, new Vector3(0, 1.0f, -1.2f), new Vector3(4.8f, 2.0f, 2.4f), Wood);                                  // stalls (back half)
            for (int i = 0; i < 4; i++)
                P(Box, root, new Vector3(-1.8f + i * 1.2f, 0.9f, 0.02f), new Vector3(0.9f, 1.2f, 0.06f), DarkWood);           // stall doors
            foreach (var x in new[] { -2.35f, 2.35f })
                P(Box, root, new Vector3(x, 1.0f, 1.2f), new Vector3(0.18f, 2.0f, 0.18f), DarkWood);                         // front posts
            P(LowPoly.Gable, root, new Vector3(0, 2.0f, 0), new Vector3(5.4f, 1.3f, 5.2f), roof, new Vector3(0, 90, 0));
            P(Box, root, new Vector3(0, 2.25f, 2.62f), new Vector3(0.7f, 0.45f, 0.03f), team);                              // banner
            // Paddock fence
            for (int i = 0; i < 6; i++)
                P(Box, root, new Vector3(-2.4f + i * 0.96f, 0.45f, 2.45f), new Vector3(0.12f, 0.9f, 0.12f), Wood);
            P(Box, root, new Vector3(0, 0.65f, 2.45f), new Vector3(4.9f, 0.08f, 0.06f), Wood);
            P(Box, root, new Vector3(0, 0.35f, 2.45f), new Vector3(4.9f, 0.08f, 0.06f), Wood);
            // Hay bales and a water trough
            P(Box, root, new Vector3(-1.6f, 0.25f, 1.4f), new Vector3(0.8f, 0.5f, 0.5f), Straw);
            P(Box, root, new Vector3(-1.4f, 0.75f, 1.4f), new Vector3(0.8f, 0.5f, 0.5f), Straw, new Vector3(0, 15, 0));
            P(Box, root, new Vector3(1.4f, 0.25f, 1.5f), new Vector3(1.2f, 0.5f, 0.4f), DarkWood);
            P(Box, root, new Vector3(1.4f, 0.46f, 1.5f), new Vector3(1.05f, 0.06f, 0.28f), new Color(0.3f, 0.5f, 0.75f));
        }

        static void Farm(Transform root, Color team)
        {
            var soil = new Color(0.45f, 0.32f, 0.2f);
            var wheat = new Color(0.88f, 0.75f, 0.3f);
            P(Box, root, new Vector3(0, 0.06f, 0), new Vector3(4.8f, 0.12f, 4.8f), soil);                                    // ploughed field
            for (int i = 0; i < 6; i++)
            {
                float z = -1.9f + i * 0.72f;
                P(Box, root, new Vector3(-0.35f, 0.32f, z), new Vector3(3.6f, 0.45f, 0.32f), i % 2 == 0 ? wheat : Color.Lerp(wheat, new Color(0.5f, 0.7f, 0.25f), 0.4f));
            }
            // Fence posts around the edge
            for (int i = 0; i < 5; i++)
            {
                float t = -2.3f + i * 1.15f;
                P(Box, root, new Vector3(t, 0.35f, 2.35f), new Vector3(0.1f, 0.7f, 0.1f), Wood);
                P(Box, root, new Vector3(t, 0.35f, -2.35f), new Vector3(0.1f, 0.7f, 0.1f), Wood);
                P(Box, root, new Vector3(-2.35f, 0.35f, t), new Vector3(0.1f, 0.7f, 0.1f), Wood);
            }
            P(Box, root, new Vector3(0, 0.55f, 2.35f), new Vector3(4.7f, 0.06f, 0.05f), Wood);
            P(Box, root, new Vector3(0, 0.55f, -2.35f), new Vector3(4.7f, 0.06f, 0.05f), Wood);
            P(Box, root, new Vector3(-2.35f, 0.55f, 0), new Vector3(0.05f, 0.06f, 4.7f), Wood);
            // Scarecrow in house colours
            P(Box, root, new Vector3(1.85f, 0.9f, 0), new Vector3(0.08f, 1.8f, 0.08f), Wood);
            P(Box, root, new Vector3(1.85f, 1.35f, 0), new Vector3(0.08f, 0.08f, 1.0f), Wood);
            P(Box, root, new Vector3(1.85f, 1.2f, 0), new Vector3(0.3f, 0.5f, 0.45f), team);
            P(LowPoly.Ico, root, new Vector3(1.85f, 1.65f, 0), Vector3.one * 0.3f, Straw);
            P(LowPoly.Cone(8), root, new Vector3(1.85f, 1.8f, 0), new Vector3(0.5f, 0.2f, 0.5f), Straw);
        }

        static void Blacksmith(Transform root, Color team)
        {
            var roof = Shapes.Darker(team, 0.55f);
            P(Box, root, new Vector3(0, 0.15f, 0), new Vector3(4.2f, 0.3f, 4.2f), DarkStone);                                // floor
            P(Box, root, new Vector3(0, 1.2f, -1.5f), new Vector3(3.8f, 1.9f, 0.6f), Stone);                                 // back wall
            P(Box, root, new Vector3(-1.6f, 1.2f, 0), new Vector3(0.6f, 1.9f, 3.6f), Stone);                                 // side wall
            P(Box, root, new Vector3(1.75f, 1.2f, 1.6f), new Vector3(0.2f, 1.9f, 0.2f), DarkWood);                           // corner posts
            P(Box, root, new Vector3(1.75f, 1.2f, -1.0f), new Vector3(0.2f, 1.9f, 0.2f), DarkWood);
            P(LowPoly.Gable, root, new Vector3(0, 2.15f, 0), new Vector3(4.4f, 1.2f, 4.4f), roof);                            // roof
            P(LowPoly.Prism(6), root, new Vector3(-1.3f, 2.0f, -1.3f), new Vector3(0.8f, 2.4f, 0.8f), DarkStone);           // chimney
            P(LowPoly.Rock(1), root, new Vector3(-1.3f, 4.6f, -1.3f), Vector3.one * 0.5f, new Color(0.6f, 0.6f, 0.62f));     // puff of smoke
            P(Box, root, new Vector3(-0.9f, 0.6f, -0.8f), new Vector3(1.0f, 0.6f, 0.9f), DarkStone);                         // forge
            P(Box, root, new Vector3(-0.9f, 0.92f, -0.8f), new Vector3(0.7f, 0.06f, 0.6f), new Color(1f, 0.45f, 0.1f));      // glowing coals
            P(Box, root, new Vector3(0.7f, 0.45f, 0.6f), new Vector3(0.3f, 0.5f, 0.3f), DarkWood);                           // anvil stump
            P(Box, root, new Vector3(0.7f, 0.78f, 0.6f), new Vector3(0.55f, 0.18f, 0.25f), new Color(0.25f, 0.25f, 0.28f));  // anvil
            P(Box, root, new Vector3(0, 2.2f, 2.22f), new Vector3(0.7f, 0.45f, 0.03f), team);                                // sign
        }

        /// <summary>A 4 m stretch of stone wall with battlements along the top.</summary>
        static void Wall(Transform root, Color team)
        {
            P(Box, root, new Vector3(0, 0.95f, 0), new Vector3(4f, 1.9f, 0.9f), Stone);
            P(Box, root, new Vector3(0, 0.12f, 0), new Vector3(4.05f, 0.24f, 1.0f), DarkStone);                              // footing
            P(Box, root, new Vector3(0, 1.94f, 0), new Vector3(4f, 0.08f, 0.95f), DarkStone);                                // walkway
            for (int i = 0; i < 4; i++)
            {
                float x = -1.5f + i;
                P(Box, root, new Vector3(x, 2.15f, 0.36f), new Vector3(0.5f, 0.38f, 0.2f), Stone);
                P(Box, root, new Vector3(x, 2.15f, -0.36f), new Vector3(0.5f, 0.38f, 0.2f), Stone);
            }
            P(Box, root, new Vector3(0, 1.3f, 0.47f), new Vector3(0.5f, 0.6f, 0.04f), team);                                 // small house banner
        }

        /// <summary>A gatehouse the same size as a wall piece, with two doors that swing open for friends.</summary>
        static void Gate(Transform root, Color team)
        {
            // Two towers at the ends, an arch over the top
            foreach (float x in new[] { -1.65f, 1.65f })
            {
                P(Box, root, new Vector3(x, 1.25f, 0), new Vector3(0.7f, 2.5f, 1.1f), Stone);
                P(Box, root, new Vector3(x, 2.62f, 0), new Vector3(0.82f, 0.24f, 1.2f), DarkStone);
            }
            P(Box, root, new Vector3(0, 2.3f, 0), new Vector3(2.6f, 0.6f, 1.0f), Stone);                                    // lintel
            P(Box, root, new Vector3(0, 2.3f, 0.52f), new Vector3(1.2f, 0.5f, 0.04f), team);                                 // house banner
            P(Box, root, new Vector3(0, 0.03f, 0), new Vector3(2.6f, 0.06f, 1.0f), DarkWood);                                // threshold
            // Doors hinge on the towers (named so the Building can swing them)
            var left = LowPoly.Pivot(root, new Vector3(-1.3f, 0, 0), "DoorLeft");
            var right = LowPoly.Pivot(root, new Vector3(1.3f, 0, 0), "DoorRight");
            P(Box, left, new Vector3(0.65f, 1.0f, 0), new Vector3(1.28f, 2.0f, 0.16f), Wood);
            P(Box, right, new Vector3(-0.65f, 1.0f, 0), new Vector3(1.28f, 2.0f, 0.16f), Wood);
            P(Box, left, new Vector3(0.65f, 1.4f, 0), new Vector3(1.3f, 0.12f, 0.2f), Steel);                                // iron bands
            P(Box, left, new Vector3(0.65f, 0.6f, 0), new Vector3(1.3f, 0.12f, 0.2f), Steel);
            P(Box, right, new Vector3(-0.65f, 1.4f, 0), new Vector3(1.3f, 0.12f, 0.2f), Steel);
            P(Box, right, new Vector3(-0.65f, 0.6f, 0), new Vector3(1.3f, 0.12f, 0.2f), Steel);
        }

        static void Watchtower(Transform root, Color team)
        {
            var roof = Shapes.Darker(team, 0.75f);
            P(LowPoly.Prism(8, 0.78f), root, Vector3.zero, new Vector3(2.3f, 5f, 2.3f), Stone);                             // tapered tower
            P(Box, root, new Vector3(0, 1.0f, 1.05f), new Vector3(0.6f, 1.2f, 0.08f), DarkWood);                             // door
            P(Box, root, new Vector3(0, 3.2f, 0.92f), new Vector3(0.18f, 0.5f, 0.06f), Window);                              // arrow slit
            P(Box, root, new Vector3(0, 5.1f, 0), new Vector3(2.6f, 0.25f, 2.6f), Wood);                                     // platform
            Battlements(root, 1.2f, 1.2f, 5.42f, 0.34f, Stone);
            foreach (var c in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                P(Box, root, new Vector3(c.x * 1.1f, 5.9f, c.y * 1.1f), new Vector3(0.14f, 1.4f, 0.14f), DarkWood);         // roof posts
            P(LowPoly.Cone(4), root, new Vector3(0, 6.55f, 0), new Vector3(3.6f, 1.6f, 3.6f), roof, new Vector3(0, 45, 0));  // pyramid roof
            Flag(root, new Vector3(0, 8.0f, 0), 1.3f, team);
        }

        // ---------- Resources and scenery ----------

        public static void BuildGoldMine(Transform root)
        {
            if (TryCustom("GoldMine", root, Color.white)) return;
            P(LowPoly.Rock(1), root, new Vector3(0, 0.5f, -0.2f), new Vector3(3.0f, 1.8f, 2.6f), DarkStone);
            P(LowPoly.Rock(2), root, new Vector3(-0.9f, 0.4f, 0.6f), new Vector3(1.6f, 1.2f, 1.5f), Stone);
            P(LowPoly.Rock(3), root, new Vector3(1.0f, 0.3f, 0.7f), new Vector3(1.3f, 1.0f, 1.2f), Stone);
            P(LowPoly.Rock(4), root, new Vector3(0.3f, 1.35f, -0.3f), new Vector3(1.1f, 0.8f, 1.0f), Stone);
            // Gold veins
            P(LowPoly.Rock(5), root, new Vector3(0.5f, 1.2f, 0.5f), Vector3.one * 0.55f, GoldColor);
            P(LowPoly.Rock(2), root, new Vector3(-0.6f, 0.95f, 0.9f), Vector3.one * 0.4f, GoldColor);
            P(LowPoly.Rock(3), root, new Vector3(1.2f, 0.75f, 1.0f), Vector3.one * 0.35f, GoldColor);
            P(LowPoly.Rock(4), root, new Vector3(-0.2f, 1.7f, -0.1f), Vector3.one * 0.3f, GoldColor);
            // Mine entrance
            P(Box, root, new Vector3(0, 0.6f, 1.25f), new Vector3(0.9f, 1.1f, 0.2f), Window);
            P(Box, root, new Vector3(-0.5f, 0.65f, 1.35f), new Vector3(0.14f, 1.3f, 0.14f), Wood);
            P(Box, root, new Vector3(0.5f, 0.65f, 1.35f), new Vector3(0.14f, 1.3f, 0.14f), Wood);
            P(Box, root, new Vector3(0, 1.32f, 1.35f), new Vector3(1.3f, 0.16f, 0.18f), Wood);
        }

        public static void BuildTree(Transform root)
        {
            if (TryCustom("Tree", root, Color.white)) return;
            float h = Random.Range(0.85f, 1.25f);
            var trunk = new Color(0.38f, 0.25f, 0.15f);
            if (Random.value < 0.6f)
            {
                // Pine: stacked cones
                var green = new Color(0.12f, Random.Range(0.36f, 0.46f), 0.18f);
                P(LowPoly.Prism(6, 0.7f), root, Vector3.zero, new Vector3(0.32f, 1.0f * h, 0.32f), trunk);
                P(LowPoly.Cone(7), root, new Vector3(0, 0.7f * h, 0), new Vector3(1.9f, 1.6f, 1.9f) * h, green);
                P(LowPoly.Cone(7), root, new Vector3(0, 1.6f * h, 0), new Vector3(1.5f, 1.4f, 1.5f) * h, Color.Lerp(green, Color.white, 0.06f));
                P(LowPoly.Cone(7), root, new Vector3(0, 2.4f * h, 0), new Vector3(1.0f, 1.2f, 1.0f) * h, Color.Lerp(green, Color.white, 0.12f));
            }
            else
            {
                // Broadleaf: trunk and a few leafy blobs
                var green = new Color(0.25f, Random.Range(0.5f, 0.62f), 0.2f);
                P(LowPoly.Prism(6, 0.7f), root, Vector3.zero, new Vector3(0.35f, 1.5f * h, 0.35f), trunk);
                P(LowPoly.Rock(Random.Range(0, 6)), root, new Vector3(0, 2.1f * h, 0), new Vector3(1.9f, 1.6f, 1.9f) * h, green);
                P(LowPoly.Rock(Random.Range(0, 6)), root, new Vector3(0.45f, 2.6f * h, 0.2f), Vector3.one * 1.1f * h, Color.Lerp(green, Color.white, 0.08f));
                P(LowPoly.Rock(Random.Range(0, 6)), root, new Vector3(-0.4f, 2.5f * h, -0.25f), Vector3.one * 1.0f * h, Color.Lerp(green, Color.black, 0.08f));
            }
            root.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }

        /// <summary>Small rocks, bushes and flowers scattered around for decoration (no collision).</summary>
        public static void Decoration(Transform parent, Vector3 pos)
        {
            var root = LowPoly.Pivot(parent, pos, "Decoration");
            root.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            float r = Random.value;
            if (r < 0.4f)
                P(LowPoly.Rock(Random.Range(0, 6)), root, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.3f, 0.45f) * Random.Range(0.6f, 1.4f), Color.Lerp(Stone, DarkStone, Random.value));
            else if (r < 0.8f)
                P(LowPoly.Rock(Random.Range(0, 6)), root, new Vector3(0, 0.15f, 0), new Vector3(0.7f, 0.45f, 0.7f) * Random.Range(0.6f, 1.2f), new Color(0.22f, Random.Range(0.42f, 0.55f), 0.18f));
            else
            {
                var petal = Random.value < 0.5f ? new Color(0.95f, 0.9f, 0.3f) : new Color(0.9f, 0.4f, 0.5f);
                for (int i = 0; i < 4; i++)
                    P(LowPoly.Ico, root, new Vector3(Random.Range(-0.3f, 0.3f), 0.12f, Random.Range(-0.3f, 0.3f)), Vector3.one * 0.12f, petal);
            }
        }

        /// <summary>A flat patch of trodden earth, e.g. around a castle.</summary>
        public static void GroundPatch(Transform parent, Vector3 pos, float radius, Color color)
        {
            P(LowPoly.Prism(12), parent, pos + new Vector3(0, 0.01f, 0), new Vector3(radius * 2f, 0.02f, radius * 2f), color);
        }
    }
}
