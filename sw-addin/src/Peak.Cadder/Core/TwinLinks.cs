using System;
using System.Collections.Generic;
using Peak.Cadder.Core.Model;

namespace Peak.Cadder.Core
{
    /// <summary>
    /// Finds links that are one link in two or more parts.
    ///
    /// A link is often made of two plates, one each side of the bodies it
    /// joins, and each plate is its own component. Each plate turns on the
    /// same two pin lines: one line on the body at one end, one on the body
    /// at the other end. Two bodies on the same two parallel lines cannot
    /// move against each other. With both ends in place, the turn of each
    /// plate is the direction from one line to the other, the same for both.
    ///
    /// Kept as separate bodies, the plates make a ring of their own that
    /// holds nothing new: palm, plate, finger, other plate, palm. The rig
    /// then solves the finger twice, once for each plate, and the two
    /// solves fight (an ROV gripper, 2026-11-29: each finger was a
    /// parallelogram with a two-plate link, a turn of the wrist spun a
    /// finger on its pin, and each plate came out as an input of its own).
    ///
    /// Found here, the plates are welded into one body, and that body has
    /// one joint at each end. A pin of a plate can let it slide along the
    /// pin (a concentric mate only). Two such plates could then slide
    /// apart, but that is a fit, not a motion of the mechanism, and the ring
    /// narrowing removes that slide from a link on two pins anyway.
    /// </summary>
    public static class TwinLinks
    {
        /// <summary>Two lines closer than this are one line, in metres.</summary>
        public const double LineTolerance = 1e-5;

        /// <summary>Two axes whose cross product is smaller than this are
        /// parallel.</summary>
        public const double ParallelTolerance = 1e-6;

        /// <summary>
        /// The pairs of components to weld, one component of each twin, and
        /// a note for each set of twins. Only moving groups are twins. A
        /// joint that is not a hinge or a hinge with a slide is ignored here.
        /// </summary>
        public static List<string[]> Find(
            IList<RigidGroup> groups, IList<RigJoint> joints, List<string> notes = null)
        {
            var welds = new List<string[]>();
            var byId = new Dictionary<string, RigidGroup>();
            foreach (var g in groups) byId[g.Id] = g;

            // For each moving group, its pins: the other group and the line.
            var pins = new Dictionary<string, List<Pin>>();
            foreach (var j in joints)
            {
                if (j.Type != JointType.Revolute && j.Type != JointType.Cylindrical) continue;
                if (j.Axis == null || j.Origin == null || MathOps.Norm(j.Axis) < 1e-12) continue;
                if (j.ParentGroup == j.ChildGroup) continue;
                AddPin(pins, byId, j.ParentGroup, j.ChildGroup, j);
                AddPin(pins, byId, j.ChildGroup, j.ParentGroup, j);
            }

            var ids = new List<string>(pins.Keys);
            ids.Sort(string.CompareOrdinal);
            var parent = new Dictionary<string, string>();
            Func<string, string> find = null;
            find = x =>
            {
                string p;
                if (!parent.TryGetValue(x, out p) || p == x) return x;
                p = find(p);
                parent[x] = p;
                return p;
            };
            var why = new Dictionary<string, string>();

            for (int a = 0; a < ids.Count; a++)
                for (int b = a + 1; b < ids.Count; b++)
                {
                    string reason = Twins(pins[ids[a]], pins[ids[b]]);
                    if (reason == null) continue;
                    string ra = find(ids[a]), rb = find(ids[b]);
                    if (ra == rb) continue;
                    parent[rb] = ra;
                    welds.Add(new[] { FirstComponent(byId[ids[a]]), FirstComponent(byId[ids[b]]) });
                    why[ids[a] + "+" + ids[b]] = reason;
                }

            if (notes != null)
                foreach (var kv in why)
                    notes.Add("twin links " + kv.Key + ": " + kv.Value
                        + ", so they cannot move against each other and are welded into one body");
            welds.RemoveAll(w => w[0] == null || w[1] == null);
            return welds;
        }

        private sealed class Pin
        {
            public string Other;
            public double[] Axis;
            public double[] Origin;
            public string Joint;
        }

        private static void AddPin(
            Dictionary<string, List<Pin>> pins, Dictionary<string, RigidGroup> byId,
            string group, string other, RigJoint j)
        {
            RigidGroup g;
            if (!byId.TryGetValue(group, out g) || g.Grounded || g.Components.Count == 0) return;
            if (!byId.ContainsKey(other)) return;
            List<Pin> list;
            if (!pins.TryGetValue(group, out list)) pins[group] = list = new List<Pin>();
            list.Add(new Pin { Other = other, Axis = MathOps.Normalized(j.Axis), Origin = j.Origin, Joint = j.Id });
        }

        /// <summary>Why the two groups are twins, or null. Each must turn on
        /// one line of a body P and on one line of a body F, the same two
        /// lines for both, with the two lines parallel and apart.</summary>
        private static string Twins(List<Pin> a, List<Pin> b)
        {
            foreach (var ap in a)
                foreach (var bp in b)
                {
                    if (ap.Other != bp.Other || !SameLine(ap, bp)) continue;
                    foreach (var af in a)
                    {
                        if (af.Other == ap.Other) continue;
                        if (!Parallel(af.Axis, ap.Axis) || SameLine(af, ap)) continue;
                        foreach (var bf in b)
                        {
                            if (bf.Other != af.Other || !SameLine(af, bf)) continue;
                            return "both turn on the pins of " + ap.Other + " (" + ap.Joint + ", "
                                + bp.Joint + ") and of " + af.Other + " (" + af.Joint + ", " + bf.Joint + ")";
                        }
                    }
                }
            return null;
        }

        private static bool Parallel(double[] u, double[] v)
        {
            return MathOps.Norm(MathOps.Cross(u, v)) < ParallelTolerance;
        }

        private static bool SameLine(Pin p, Pin q)
        {
            if (!Parallel(p.Axis, q.Axis)) return false;
            var foot = MathOps.ClosestPointOnLineToPoint(q.Origin, p.Axis, p.Origin);
            return Math.Sqrt(MathOps.Distance2(foot, q.Origin)) < LineTolerance;
        }

        private static string FirstComponent(RigidGroup g)
        {
            return g.Components.Count > 0 ? g.Components[0] : null;
        }
    }
}
