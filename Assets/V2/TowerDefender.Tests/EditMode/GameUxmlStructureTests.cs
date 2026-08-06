using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace TowerDefender.Tests
{
    /// <summary>
    /// PR S3b — Game.uxml structure contract (H1/H3/U2, D5/D6). Loads the REAL
    /// Game.uxml asset and asserts the exact tree the S3a HudPresenterTests fixed
    /// by contract (MoneyLabel / TimeLabel / HealthLabel inside hud-root):
    /// hud-root is a CHILD of screen-container (gating free — born hidden with
    /// it, H2 by composition), picking-mode Ignore so pointer events pass
    /// through to the placement target (H3), and result-overlay stays the last
    /// root child so the terminal overlay paints on top (U2 preserved).
    /// </summary>
    public class GameUxmlStructureTests
    {
        private const string UxmlPath = "Assets/V2/UI/Game/Game.uxml";
        private const string ScreenContainerName = "screen-container";
        private const string HudRootName = "hud-root";
        private const string ResultOverlayName = "result-overlay";
        private const string MoneyLabelName = "MoneyLabel";
        private const string TimeLabelName = "TimeLabel";
        private const string HealthLabelName = "HealthLabel";

        private static VisualElement CloneGameUxml()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            Assert.IsNotNull(tree, "Game.uxml must exist and import without errors");
            return tree.CloneTree();
        }

        [Test]
        public void HudRoot_IsChildOfScreenContainer_WithExactLabelNames()
        {
            var root = CloneGameUxml();

            var screenContainer = root.Q<VisualElement>(ScreenContainerName);
            Assert.IsNotNull(screenContainer, "screen-container must exist (H1)");

            // H1 — hud-root is a CHILD of screen-container (D5: gating by
            // composition — born hidden, revealed together with the container).
            var hudRoot = screenContainer.Q<VisualElement>(HudRootName);
            Assert.IsNotNull(hudRoot,
                "H1: hud-root must be a child of screen-container");

            // Label names are the S3a presenter contract — a mismatch breaks wiring.
            Assert.IsNotNull(hudRoot.Q<Label>(MoneyLabelName),
                "H1: MoneyLabel must exist under hud-root (presenter contract)");
            Assert.IsNotNull(hudRoot.Q<Label>(TimeLabelName),
                "H1: TimeLabel must exist under hud-root (presenter contract)");
            Assert.IsNotNull(hudRoot.Q<Label>(HealthLabelName),
                "H1: HealthLabel must exist under hud-root (presenter contract)");
        }

        [Test]
        public void HudRoot_UsesPickingIgnore_SoClicksPassThroughToPlacement()
        {
            var root = CloneGameUxml();

            var hudRoot = root.Q<VisualElement>(HudRootName);
            Assert.IsNotNull(hudRoot, "H1: hud-root must exist in Game.uxml");

            // H3 — picking-mode Ignore (D6, legacy Hud.uxml precedent): the root
            // is skipped by picking so pointer events fall through to
            // screen-container where PlacementClickCatcher lives.
            Assert.AreEqual(PickingMode.Ignore, hudRoot.pickingMode,
                "H3: hud-root must use picking-mode Ignore so placement clicks pass through");
        }

        [Test]
        public void ResultOverlay_RemainsLastRootChild_SoTerminalOverlayPaintsOnTop()
        {
            var root = CloneGameUxml();

            var screenContainer = root.Q<VisualElement>(ScreenContainerName);
            var overlay = root.Q<VisualElement>(ResultOverlayName);
            Assert.IsNotNull(screenContainer, "screen-container must exist (U2)");
            Assert.IsNotNull(overlay, "result-overlay must exist (U2)");

            // U2 (mirror of GameE2ETests): overlay after screen-container + last
            // root child. hud-root lives INSIDE screen-container, so these hold.
            Assert.Greater(root.IndexOf(overlay), root.IndexOf(screenContainer),
                "U2: result-overlay must come after screen-container in the tree");
            Assert.AreEqual(root.childCount - 1, root.IndexOf(overlay),
                "U2: result-overlay must stay the last/topmost child of the root");
        }
    }
}
