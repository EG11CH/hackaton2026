using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private enum FixtureMode { Closed, Open, Shelf }

        [System.Serializable]
        private struct Fixture
        {
            public Spot Id;
            public FixtureMode Mode;
            public Texture2D Texture;
            public Rect Area;

            public bool Visible(Spot? cabinet)
            {
                return cabinet.HasValue ? cabinet == Id && Mode != FixtureMode.Closed : Mode == FixtureMode.Closed;
            }
        }

        [SerializeField] private Fixture[] fixtures;
        [SerializeField] private Texture2D buffetLeftDoor;
        [SerializeField] private Texture2D buffetRightDoor;

        private bool ActiveFixture(Spot id) => kitchenPhase == KitchenPhase.Search ||
            (kitchenPhase == KitchenPhase.StorePot && id == Spot.Drawer) ||
            (kitchenPhase == KitchenPhase.FetchCream && id == Spot.Fridge);

        private bool FindFixture(Vector2 pointer, Spot? cabinet, out Fixture result)
        {
            foreach (Fixture piece in fixtures)
            {
                if (ActiveFixture(piece.Id) && piece.Mode != FixtureMode.Shelf && piece.Visible(cabinet) && SpriteContains(piece.Area, piece.Texture, pointer))
                {
                    result = piece;
                    return true;
                }
            }
            result = default;
            return false;
        }

        private void DrawFixtures(Spot? cabinet, Vector2 pointer, bool active)
        {
            bool interactive = active && !KitchenQuestArea.Contains(pointer) && !pullingStool;
            if (cabinet == Spot.Drawer && kitchenPhase == KitchenPhase.StorePot && PotInDrawer.Contains(pointer))
                interactive = false;
            bool upper = interactive && !cabinet.HasValue && FindFixture(pointer, null, out Fixture hit)
                && hit.Id == Spot.Cupboard;
            foreach (Fixture piece in fixtures)
            {
                if (!piece.Visible(cabinet))
                    continue;
                bool hover = interactive && ActiveFixture(piece.Id) && piece.Mode != FixtureMode.Shelf && SpriteContains(piece.Area, piece.Texture, pointer);
                DrawSceneSprite(piece.Area, piece.Texture, hover && !upper);
                if (piece.Id == Spot.Buffet && piece.Mode == FixtureMode.Closed)
                {
                    DrawSceneSprite(new Rect(221, 191, 125, 267), buffetLeftDoor);
                    DrawSceneSprite(new Rect(349, 191, 125, 267), buffetRightDoor);
                }
            }
            if (upper) OutlineRectangle(new Rect(540, 165, 640, 146));
        }

        private static void OutlineRectangle(Rect r)
        {
            const float edge = 3;
            Fill(new Rect(r.x, r.y, r.width, edge), Cream);
            Fill(new Rect(r.x, r.yMax - edge, r.width, edge), Cream);
            Fill(new Rect(r.x, r.y, edge, r.height), Cream);
            Fill(new Rect(r.xMax - edge, r.y, edge, r.height), Cream);
        }
    }
}
