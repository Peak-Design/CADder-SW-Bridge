# CADder Bridge 1.2.2

Changes to how appearances are read from an assembly, and to joint limits
that a linear actuator drives. Use it with
[CADder 1.2.4](https://github.com/Peak-Design/CADder/releases/latest) or
later.

## Install

1. Close SolidWorks.
2. Run `CADder-Bridge-1.2.2-setup.exe` below. It replaces the version you
   have.
3. Use CADder 1.2.4 or later in Blender for the matching fixes of
   projected images and material names. CADder Bridge 1.2.2 works with
   every CADder 1.2.

The `.zip` holds the same add-in files for a manual install in SolidWorks.
It is not a Blender add-on, so do not install it in Blender.

## Appearances

- **Appearances at every assembly level.** Before, CADder Bridge read the
  appearance of a part and an appearance applied to a component in its
  parent assembly. It now also reads:
  - an appearance applied to a subassembly document as a whole,
  - an appearance that a subassembly applies to a component inside it,
  - an appearance applied to the whole top assembly.
- **The SolidWorks order of precedence.** CADder Bridge looks at each level
  from the part up to the top assembly. An appearance on a higher level
  replaces the appearance from a lower level, as in SolidWorks.
- **Lightweight subassemblies.** SolidWorks gives no appearances for a
  lightweight subassembly. CADder Bridge now resolves each subassembly
  before it reads its appearances.

## Joint limits

- **A hinge driven by a linear actuator can pass a dead centre.** When a
  linear joint with a stroke limit drives a hinge (for example a gas strut
  or a hydraulic cylinder), CADder Bridge calculates the hinge limits from
  the triangle of the hinge axis and the two ends of the actuator. Before,
  the hinge range stopped where this triangle is flat, and it stayed on the
  same side as the rest pose. Now, when the stroke reaches the shortest or
  the longest length that the triangle allows, the range continues through
  that point to the other side. When the stroke reaches both, the hinge has
  no limit.

  Example: a lid on gas struts that are mounted near the hinge line. The
  lid now opens in the same direction as in SolidWorks.
