using System.Collections.Generic;
using Peak.Cadder.Core;
using Peak.Cadder.Core.Model;
using Xunit;
using static Peak.Cadder.Tests.FixtureBuilder;

namespace Peak.Cadder.Tests
{
    /// <summary>
    /// A gripper with two fingers. Each finger hangs from the palm on two
    /// parallel links of the same length, so it moves as a parallelogram and
    /// does not turn. One link is a single bar. The other is two plates, one
    /// each side of the finger, on the same two pin lines. Finger B is finger
    /// A mirrored about the palm's X plane, and a symmetric mate makes the
    /// bar of B follow the bar of A. A face of a plate of A lies flat on a
    /// face of a plate of B.
    ///
    /// Groups: g000 palm, g001 finger A, g002 finger B, g003 bar A,
    /// g004 and g005 plates of A, g006 bar B, g007 and g008 plates of B.
    /// Joints, side A: j001 palm/bar, j002 bar/finger, j003 palm/plate 1,
    /// j004 plate 1/finger, j005 palm/plate 2, j006 plate 2/finger. Side B:
    /// j007 to j012 in the same order. j013 is the face contact between
    /// plate 1 of A and plate 1 of B.
    /// </summary>
    public class TwinLinkGripperTests
    {
        private static void Build(bool platesWelded,
            out List<RigidGroup> groups, out List<RigJoint> joints)
        {
            string[] names = { "palm", "finger A", "finger B", "bar A", "plate A1", "plate A2",
                               "bar B", "plate B1", "plate B2" };
            groups = new List<RigidGroup>();
            for (int i = 0; i < names.Length; i++)
            {
                var g = new RigidGroup
                {
                    Id = "g" + i.ToString("000"),
                    Name = names[i],
                    Grounded = i == 0,
                    Components = { "c" + (i + 1).ToString("000") },
                };
                groups.Add(g);
            }

            joints = new List<RigJoint>();
            foreach (double side in new[] { 1.0, -1.0 })
            {
                int first = side > 0 ? 1 : 7;
                string finger = side > 0 ? "g001" : "g002";
                string bar = side > 0 ? "g003" : "g006";
                string plate1 = side > 0 ? "g004" : "g007";
                string plate2 = side > 0 ? "g005" : "g008";
                // The plates of B sit at other heights than the plates of A,
                // so plate A1 and plate B1 are face to face at z -0.025.
                double z1 = side > 0 ? -0.03 : -0.02, z2 = side > 0 ? 0.03 : 0.02;
                joints.Add(Pin(first, "g000", bar, P(side * 0.03, 0, 0)));
                joints.Add(Pin(first + 1, bar, finger, P(side * 0.035, -0.06, 0)));
                joints.Add(Pin(first + 2, "g000", plate1, P(side * 0.01, 0, z1)));
                joints.Add(Pin(first + 3, plate1, finger, P(side * 0.015, -0.06, z1)));
                joints.Add(Pin(first + 4, "g000", plate2, P(side * 0.01, 0, z2)));
                joints.Add(Pin(first + 5, plate2, finger, P(side * 0.015, -0.06, z2)));
            }
            joints.Add(new RigJoint
            {
                Id = "j013",
                Type = JointType.Planar,
                ParentGroup = "g004",
                ChildGroup = "g007",
                Axis = (double[])Z.Clone(),
                SecondaryAxis = (double[])X.Clone(),
                Origin = P(0, -0.03, -0.025),
            });

            if (!platesWelded) return;
            // What the export does with the twins: the second plate of each
            // link joins the first, and the pair has one joint at each end,
            // as the classifier makes of the mates of the two plates.
            groups.RemoveAll(g => g.Id == "g005" || g.Id == "g008");
            groups.Find(g => g.Id == "g004").Components.Add("c006");
            groups.Find(g => g.Id == "g007").Components.Add("c009");
            joints.RemoveAll(j => j.Id == "j005" || j.Id == "j006" || j.Id == "j011" || j.Id == "j012");
        }

        private static RigJoint Pin(int number, string parent, string child, double[] origin)
        {
            return new RigJoint
            {
                Id = "j" + number.ToString("000"),
                Type = JointType.Revolute,
                ParentGroup = parent,
                ChildGroup = child,
                Axis = (double[])Z.Clone(),
                SecondaryAxis = (double[])X.Clone(),
                Origin = origin,
            };
        }

        [Fact]
        public void ThePlatesOfEachLinkAreTwins()
        {
            Build(false, out var groups, out var joints);
            var notes = new List<string>();
            var welds = TwinLinks.Find(groups, joints, notes);

            var pairs = new HashSet<string>();
            foreach (var w in welds) pairs.Add(w[0] + "+" + w[1]);
            Assert.Equal(new HashSet<string> { "c005+c006", "c008+c009" }, pairs);
            Assert.Equal(2, notes.Count);
        }

        [Fact]
        public void ABarAndAPlateOnOtherPinsAreNoTwins()
        {
            Build(false, out var groups, out var joints);
            // Without the second plates, no two bodies share both pin lines.
            groups.RemoveAll(g => g.Id == "g005" || g.Id == "g008");
            joints.RemoveAll(j => j.Id == "j005" || j.Id == "j006" || j.Id == "j011" || j.Id == "j012");
            Assert.Empty(TwinLinks.Find(groups, joints));
        }

        [Fact]
        public void TwoBodiesOnOneLineOnlyAreNoTwins()
        {
            // Two wheels on one axle of a frame, each also pinned to the
            // frame's other end on its own line: no common second line.
            var groups = new List<RigidGroup>
            {
                new RigidGroup { Id = "g000", Grounded = true, Components = { "c001" } },
                new RigidGroup { Id = "g001", Components = { "c002" } },
                new RigidGroup { Id = "g002", Components = { "c003" } },
                new RigidGroup { Id = "g003", Components = { "c004" } },
            };
            var joints = new List<RigJoint>
            {
                Pin(1, "g000", "g001", P(0, 0, 0)),
                Pin(2, "g000", "g002", P(0, 0, 0.05)),
                Pin(3, "g001", "g003", P(0.1, 0, 0)),
                Pin(4, "g002", "g003", P(0.2, 0, 0.05)),
            };
            Assert.Empty(TwinLinks.Find(groups, joints));
        }

        [Fact]
        public void OneInputMovesBothFingersWithThePlatesWelded()
        {
            Build(true, out var groups, out var joints);
            var loops = LoopAnalyzer.Analyze(groups, joints);

            // As SymmetricCoupler does: bar B follows bar A, mirrored.
            var barB = loops.Joints.Find(j => j.Id == "j007");
            barB.Coupling = new JointCoupling { Kind = "gear", DriverJoint = "j001", Ratio = -1 };
            // As ExportCommand does once a coupling has a driver.
            var again = LoopAnalyzer.Analyze(groups, loops.Joints);
            LoopAnalyzer.PruneDrivenInputs(again);

            RigLoop LoopWith(string joint) => again.Loops.Find(
                lp => lp.MemberJoints.Contains(joint) && lp.ClosureKind == "ik");
            var loopA = LoopWith("j001");
            var loopB = LoopWith("j007");
            Assert.NotNull(loopA);
            Assert.NotNull(loopB);
            Assert.Equal("j001", loopA.SuggestedDriverJoint);
            // The mirrored bar drives finger B's loop. In the solved chain,
            // the loop would set it and the coupling would do nothing.
            Assert.Equal("j007", loopB.SuggestedDriverJoint);
            Assert.NotEqual("j007", loopB.ClosureJoint);
            Assert.Empty(ConsumerRigCheck.EveryOption(groups, again));

            // Each finger is a mechanism of its own, and finger B offers no
            // input of its own: it follows bar A. The face contact between
            // the fingers holds nothing, so it joins neither and offers
            // nothing.
            var mechA = again.Mechanisms.Find(m => m.LoopIds.Contains(loopA.Id));
            var mechB = again.Mechanisms.Find(m => m.LoopIds.Contains(loopB.Id));
            Assert.NotSame(mechA, mechB);
            Assert.Equal("j001", mechA.Inputs[0].Joint);
            Assert.Equal("j007", Assert.Single(mechB.Inputs).Joint);
            var contact = again.Loops.Find(lp => lp.MemberJoints.Contains("j013"));
            var mechContact = again.Mechanisms.Find(m => m.LoopIds.Contains(contact.Id));
            Assert.Single(mechContact.LoopIds);
            Assert.Empty(mechContact.Inputs);
        }
    }
}
