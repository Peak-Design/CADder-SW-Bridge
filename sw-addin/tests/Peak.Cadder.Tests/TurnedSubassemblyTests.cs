using System;
using System.Collections.Generic;
using Peak.Cadder.Core;
using Peak.Cadder.Core.Model;
using Xunit;
using static Peak.Cadder.Tests.FixtureBuilder;

namespace Peak.Cadder.Tests
{
    /// <summary>
    /// A flexible subassembly that sits turned in the assembly around it. Its
    /// own mates are read through its document, so their geometry is at the
    /// document pose. Each child's MatePoseDelta carries that to the
    /// instance. Alone, the document pose and the instance pose are the same,
    /// and nothing shows. Inside a larger assembly they are not (an ROV with
    /// two manipulators, 2026-11-29: each manipulator rigged correctly alone,
    /// and inside the ROV its jaw lost its mirror and its pins sat far along
    /// their axes from the parts).
    /// </summary>
    public class TurnedSubassemblyTests
    {
        /// <summary>A turn of 45 degrees about Y, then a move. A quarter turn
        /// can map a wrong plane onto a right one by chance.</summary>
        private static double[,] Turned()
        {
            double c = Math.Cos(Math.PI / 4.0), s = Math.Sin(Math.PI / 4.0);
            var m = MathOps.Identity4();
            m[0, 0] = c; m[0, 2] = s;
            m[2, 0] = -s; m[2, 2] = c;
            m[0, 3] = 0.3; m[1, 3] = 0.1; m[2, 3] = -0.2;
            return m;
        }

        /// <summary>A quarter turn about Y, then a move: a box stays a box.</summary>
        private static double[,] QuarterTurned()
        {
            var m = MathOps.Identity4();
            m[0, 0] = 0; m[0, 2] = 1;
            m[2, 0] = -1; m[2, 2] = 0;
            m[0, 3] = 0.3; m[1, 3] = 0.1; m[2, 3] = -0.2;
            return m;
        }

        private static void Turn(RigJoint j, double[,] m)
        {
            if (j.Origin != null) j.Origin = MathOps.TransformPoint(m, j.Origin);
            if (j.Axis != null) j.Axis = MathOps.Normalized(MathOps.RotateVector(m, j.Axis));
            if (j.SecondaryAxis != null)
                j.SecondaryAxis = MathOps.Normalized(MathOps.RotateVector(m, j.SecondaryAxis));
        }

        /// <summary>
        /// Two mirrored four-bars in a turned subassembly, with a symmetric
        /// mate on a plane of the frame. The joints are at the instance pose,
        /// as the classifier gives them. The plane comes from the document.
        /// It must reach the instance pose too, or the mirror of crank A
        /// misses crank B and the second four-bar takes an input of its own.
        /// </summary>
        [Fact]
        public void TheMirrorPlaneOfATurnedSubassemblyFollowsItsParts()
        {
            MirroredFourBars.Build(out var groups, out var joints, out var graph, out var grouping);
            var turn = Turned();
            var sub = Comp("c100", "linkage", isFixed: true);
            sub.Solving = "flexible";
            foreach (var c in graph.Components)
            {
                c.ParentId = "c100";
                c.MatePoseDelta = turn;
            }
            graph.Components.Add(sub);
            // The plane on the frame, as the mate in the document has it.
            graph.Mates.Clear();
            graph.Mates.Add(Mate("Symmetric1", "swMateSYMMETRIC",
                PlaneEnt("c003", X, P(0.35, 0.2, 0)),
                PlaneEnt("c006", X, P(-0.35, 0.2, 0)),
                PlaneEnt("c001", X, P(0, 0, 0))));
            foreach (var j in joints) Turn(j, turn);

            var loops = LoopAnalyzer.Analyze(groups, joints);
            var warnings = SymmetricCoupler.Resolve(graph, grouping, loops.Joints, loops.Loops);

            Assert.Empty(warnings);
            var crankB = loops.Joints.Find(j => j.Id == "j005");
            Assert.NotNull(crankB.Coupling);
            Assert.Equal("j001", crankB.Coupling.DriverJoint);
            Assert.Equal(-1.0, crankB.Coupling.Ratio.Value, 9);
        }

        /// <summary>
        /// A link on a pin of a fixed base, both in a turned subassembly. The
        /// mate's cylinder sits at the base, 0.5 m along the pin from the
        /// link. The origin goes along the pin onto the link, at the
        /// instance pose, where the link's box is.
        /// </summary>
        [Fact]
        public void APinOfATurnedSubassemblySitsOnItsPart()
        {
            var turn = QuarterTurned();
            var sub = Comp("c000", "arm", isFixed: true);
            sub.Solving = "flexible";
            var fixedBase = Comp("c001", "base");
            fixedBase.ParentId = "c000";
            fixedBase.FixedInSubassembly = true;
            fixedBase.MatePoseDelta = turn;
            var link = Comp("c002", "link");
            link.ParentId = "c000";
            link.MatePoseDelta = turn;
            // The link at the document pose: x 0.08 to 0.3, z 0.5 to 0.52.
            // Its box is read at the instance pose.
            var corners = new List<double[]>();
            foreach (double x in new[] { 0.08, 0.3 })
                foreach (double y in new[] { -0.02, 0.02 })
                    foreach (double z in new[] { 0.5, 0.52 })
                        corners.Add(MathOps.TransformPoint(turn, new[] { x, y, z }));
            link.BboxMin = new double[3];
            link.BboxMax = new double[3];
            for (int k = 0; k < 3; k++)
            {
                link.BboxMin[k] = double.MaxValue;
                link.BboxMax[k] = double.MinValue;
                foreach (var p in corners)
                {
                    link.BboxMin[k] = Math.Min(link.BboxMin[k], p[k]);
                    link.BboxMax[k] = Math.Max(link.BboxMax[k], p[k]);
                }
            }

            var graph = Graph(
                new[] { sub, fixedBase, link },
                Concentric("Concentric1", "c001", "c002", Z, P(0.1, 0, 0.0)),
                CoincidentPlanes("Coincident1", "c001", "c002", Z, P(0.1, 0, 0.5)));

            var grouping = RigidGrouper.Group(graph);
            var result = JointClassifier.Classify(graph, grouping);

            var joint = Assert.Single(result.Joints);
            Assert.Equal(JointType.Revolute, joint.Type);
            // Back in the document's frame, the origin is on the pin, at the
            // link's height.
            var local = MathOps.TransformPoint(MathOps.InvertRigid(turn), joint.Origin);
            Assert.Equal(0.1, local[0], 6);
            Assert.Equal(0.0, local[1], 6);
            Assert.InRange(local[2], 0.5 - 1e-6, 0.52 + 1e-6);
        }
    }
}
