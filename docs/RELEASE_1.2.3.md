# CADder Bridge 1.2.3

Changes to how CADder Bridge finds the bodies and the mechanisms of a
linkage. Use it with
[CADder 1.2.4](https://github.com/Peak-Design/CADder/releases/latest) or
later. CADder Bridge 1.2.3 works with every CADder 1.2.

## Install

1. Close SolidWorks.
2. Run `CADder-Bridge-1.2.3-setup.exe` below. It replaces the version you
   have.

The `.zip` holds the same add-in files for a manual install in SolidWorks.
It is not a Blender add-on, so do not install it in Blender.

## Linkages

- **A link made of two or more parts is one body.** Before, each part of a
  link was a body of its own, for example a plate on each side of the
  bodies that the link joins. Each part then closed a loop of its own that
  adds no constraint. Blender solved the same body once for each loop, the
  solutions fought, and each part of the link became an input of its own.
  Now, when two bodies turn on the same two parallel pin lines, CADder
  Bridge welds them into one body. Two such bodies cannot move against each
  other.
- **A contact that holds nothing does not join two mechanisms.** A contact
  joint, such as a face of one body flat on a face of another, can close a
  loop without adding a constraint, because the hinges already keep both
  bodies in that plane. Before, such a loop joined the mechanisms on its
  two sides into one mechanism. A coupling between those mechanisms then
  counted as internal, and the coupled joint could not drive its own loop.
  Now such a loop joins no mechanisms. It is a mechanism of its own, with
  no input.

  Example: a gripper with two parallelogram fingers, a link of two plates
  on each finger, and a symmetric mate between the fingers. The rig now has
  one jaw input, both fingers stay parallel to the palm, and they move as
  mirror images.
