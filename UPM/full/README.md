# Tevlib Full 0.1.2

Complete framework snapshot. Unity 6000.7 or newer. Install this package instead of modular packages (not together).

UniTask 2.5.12 and Cinemachine 6.7.0 are required. Install UniTask first from the pinned Git URL (see the repository README), or configure a compatible registry. Unity registry dependencies are resolved by UPM.

Legacy RandomTweenSteps assets are preserved in Samples~ but deliberately not advertised as samples: the matching DOTween script was removed from the source project. Do not import them until you restore the compatible script.

Existing runtime/editor script names and asset GUIDs are retained. Stale references to the removed PropertyAttribute assembly have been removed in the export.
