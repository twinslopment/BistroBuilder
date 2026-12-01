using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private static readonly Rect LongSpray = Rect.MinMaxRect(.018f,.024f,.431f,.966f);
    private static readonly Rect BroadSpray = Rect.MinMaxRect(.502f,.315f,.867f,.974f);

    private void PhotographicTree(float x, float z, float y, float scale, bool golden, bool distant)
    {
        var random = new System.Random(Mathf.RoundToInt(x*79+z*163+scale*137));
        float Between(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        Vector3 At(float a,float b,float c) => new Vector3(x+a*scale,y+b*scale,z+c*scale);

        Vector3 foot = At(0,0,0);
        Vector3 shoulder = At(-.083f,1.84f,.075f);
        Vector3 crown = At(.17f,3.38f,-.126f);
        Tube("Corteza",foot,At(-.034f,.92f,.051f),.155f*scale,.107f*scale,16);
        Tube("Corteza",At(-.034f,.92f,.051f),shoulder,.107f*scale,.072f*scale,15);
        Tube("Corteza",shoulder,crown,.073f*scale,.024f*scale,13);

        if (y == 0 && !distant)
        {
            Tube("Forja",foot-Vector3.up*.008f,foot+Vector3.up*.012f,.38f,.36f,14);
            Tube("Tierra",foot+Vector3.up*.012f,foot+Vector3.up*.019f,.29f,.29f,14);
        }

        float rotation = Between(0,Mathf.PI*2f);
        for (int rootIndex=0;rootIndex<5;rootIndex++)
        {
            float angle = rotation + rootIndex * (Mathf.PI*2f/5f);
            Tube("Corteza",At(Mathf.Sin(angle)*.32f,.012f,Mathf.Cos(angle)*.30f),
                At(Mathf.Sin(angle)*.085f,.32f,Mathf.Cos(angle)*.079f),.022f*scale,.061f*scale,8);
        }

        string branches = golden ? GoldenBranches : GreenBranches;
        int limbs = distant ? 7 : 9;
        for (int limb=0;limb<limbs;limb++)
        {
            float angle = rotation+limb*Mathf.PI*2f/limbs+Between(-.28f,.29f);
            float dx = Mathf.Cos(angle), dz = Mathf.Sin(angle);
            Vector3 fork = Vector3.Lerp(shoulder,crown,Between(.07f,.63f));
            Vector3 elbow = At(dx*Between(.54f,.73f),Between(2.36f,2.91f),dz*Between(.46f,.69f));
            Vector3 tip = At(dx*Between(.99f,1.48f),Between(2.87f,3.58f),dz*Between(.99f,1.48f));
            Tube("Corteza",fork,elbow,.061f*scale,.037f*scale,10);
            Tube("Corteza",elbow,tip,.039f*scale,.013f*scale,8);

            int sideLimbs = distant ? 4 : 6;
            for (int sideBranch=0;sideBranch<sideLimbs;sideBranch++)
            {
                float t = (sideBranch+.6f)/(sideLimbs+.1f);
                float side = sideBranch%2 == 0 ? 1f : -1f;
                GrowTwig(Vector3.Lerp(elbow,tip,t),angle + side*Between(.30f,.97f),t,sideBranch);
            }
        }

        for (int tip=0;tip<(distant?13:22);tip++)
        {
            float angle = rotation + tip*2.39996f;
            float reach = Between(.14f,.92f);
            Vector3 from = At(Mathf.Cos(angle)*reach,Between(3.02f,3.69f),Mathf.Sin(angle)*reach);
            Vector3 axis = new Vector3(Mathf.Cos(angle)*.58f,Between(.44f,.95f),Mathf.Sin(angle)*.58f).normalized;
            CardOnTwig(branches,from,axis,Between(.56f,1.03f)*scale,Between(-61f,63f),tip%2==1);
        }

        void GrowTwig(Vector3 start, float angle, float t, int seed)
        {
            var direction = new Vector3(Mathf.Cos(angle),Between(.24f,.72f),Mathf.Sin(angle)).normalized;
            var end = start + direction*Between(.28f,.65f)*scale;
            Tube("Corteza",start,end,Mathf.Lerp(.022f,.009f,t)*scale,.005f*scale,distant?5:7);
            for (int spray=0;spray<(distant?2:4);spray++)
            {
                var from = Vector3.Lerp(start,end,(spray+.6f)/(distant?2f:4f));
                var growth = (direction + new Vector3(Between(-.47f,.47f),Between(-.21f,.49f),Between(-.49f,.49f))).normalized;
                CardOnTwig(branches,from,growth,Between(.50f,.91f)*scale,Between(-85f,84f),(seed+spray)%3!=1);
            }
        }
    }

    private void CardOnTwig(string branches, Vector3 from, Vector3 direction, float length, float twist, bool broad)
    {
        var side = Vector3.Cross(direction,Vector3.up);
        if (side.sqrMagnitude < .019f) side = Vector3.Cross(direction,Vector3.forward);
        side = Quaternion.AngleAxis(twist,direction)*side.normalized;
        Part(branches).Card(from,direction*length,side*length*(broad?.319f:.27f),broad?BroadSpray:LongSpray);
    }

    private void PhotographicShrub(Vector3 center, float size, float rotation, bool golden=false)
    {
        string material = golden ? GoldenBranches : GreenBranches;
        const int branches = 11;
        for (int branch=0;branch<branches;branch++)
        {
            float angle = rotation + branch*2.39996f;
            var radial = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var from = center + radial*size*(branch%3)*.125f;
            var direction = (radial*.69f + Vector3.up*(.30f+(branch%5)*.17f)).normalized;
            CardOnTwig(material,from,direction,size*(.69f+(branch%4)*.13f),branch*39f,branch%3!=1);
        }
    }
}
