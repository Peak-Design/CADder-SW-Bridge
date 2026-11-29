# CADder Bridge 1.2.4

Changes to how CADder Bridge reads the mates of a flexible subassembly
that is turned or moved in a larger assembly. Use it with
[CADder 1.2.4](https://github.com/Peak-Design/CADder/releases/latest) or
later. CADder Bridge 1.2.4 works with every CADder 1.2.

## Install

1. Close SolidWorks.
2. Run `CADder-Bridge-1.2.4-setup.exe` below. It replaces the version you
   have.

The `.zip` holds the same add-in files for a manual install in SolidWorks.
It is not a Blender add-on, so do not install it in Blender.

## Flexible subassemblies

CADder Bridge reads the mates of a flexible subassembly through the
subassembly document. Their geometry is at the pose of that document, and
CADder Bridge moves each joint from there to the pose that the subassembly
has in the assembly. Two steps used the geometry before that move. When the
subassembly sits in its own position, as it does when you open it alone,
the two poses are the same and nothing showed.

- **Symmetric mates in a subassembly become couplings again.** The mirror
  plane of a symmetric mate stayed at the pose of the document. The mirror
  of one mount then missed the other, CADder Bridge refused the coupling,
  and the two mirrored bodies each got a control of their own. The plane
  now moves with its part, as the joints do.
- **Bones sit on their parts.** The origin of a joint was put on the part
  before the joint moved to its pose in the assembly. The move then took
  the origin along the axis, away from the part. The axis was correct, so
  the rig moved correctly, but the bones were in the wrong place. Now
  CADder Bridge puts the origin on the part after the move.

  Example: two manipulators, each a flexible subassembly two levels down in
  an assembly. Each gripper now has one control again, and every bone is on
  its part, as when you send each manipulator alone.
