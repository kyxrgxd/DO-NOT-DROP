using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Tar = 0x192F36, Boot = 0x253B42, Verdigris = 0x448476;
        const int Copper = 0xBC6A3F, Pewter = 0xA8BFAD, Kelp = 0x52654A, Brine = 0x76B698;

        // A drowned man moving on his knuckles. The two sleeves are separate
        // bones so the webbed hands stay on the deck as the shoulders heave.
        sealed class DiverArm
        {
            public Transform upper, forearm, palm;
            public Vector3 shoulder;
        }

        DiverArm portArm, starboardArm;

        Puppet MakeDiver(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Водолаз") };
            p.body = Joint(p.root, "Скафандр");
            p.head = Joint(p.body, "Лопнувший шлем", V(0,1.411f,.204f));
            var suit = new Sculpt();
            // The waist trails behind the shoulders, the knees under the weight belt.
            suit.Loft(Tar,36,.089f,S(0,.239f,-.35f,.131f,.15f),
                S(0,.336f,-.346f,.298f,.232f,dye: Boot),S(.019f,.478f,-.31f,.273f,.208f),
                S(.035f,.564f,-.256f,.253f,.186f,dye: Rubber),S(0,.657f,-.22f,.266f,.231f),
                S(-.016f,.713f,-.184f,.317f,.257f,dye: Boot),S(-.02f,.803f,-.166f,.303f,.243f),
                S(0,.893f,-.115f,.37f,.282f),S(0,1.063f,-.071f,.472f,.293f,dye: Boot),
                S(.02f,1.136f,-.037f,.356f,.263f),S(.01f,1.193f,.048f,.238f,.217f),
                S(.006f,1.24f,.069f,.125f,.123f));
            suit.Loft(Hide,30,0,S(0,.513f,-.283f,.302f,.238f),
                S(0,.539f,-.274f,.302f,.236f,dye: Leather),S(0,.612f,-.234f,.303f,.241f),
                S(0,.629f,-.226f,.301f,.239f,dye: Tarnish));
            suit.Box(Tarnish,V(0,.572f,-.012f),V(.159f,.092f,.056f),.015f,V(22,0,0));
            suit.Box(Hide,V(0,.566f,.019f),V(.109f,.053f,.015f),.006f,V(22,0,0));
            for (int s=-1;s<=1;s+=2)
            {
                suit.Oval(Boot,V(s*.349f,1.002f,-.111f),V(.49f,.389f,.423f),V(-10,6*s,-12*s),24);
                suit.Box(Iron,V(.245f*s,.541f,-.136f),V(.173f,.189f,.142f),.024f,V(21,51*s,0));
                suit.Box(Verdigris,V(.241f*s,.523f,-.124f),V(.177f,.042f,.152f),.016f,V(21,51*s,0));
                // Seams, old rivets, and the triangular harness over his chest.
                suit.Loft(Leather,12,-1,S(.106f*s,.571f,-.008f,.034f,.015f),
                    S(.152f*s,.696f,.068f,.047f,.018f),S(.222f*s,.846f,.113f,.048f,.023f,dye: Hide),
                    S(.297f*s,1.01f,.167f,.056f,.019f),S(.302f*s,1.114f,.126f,.043f,.02f),
                    S(.283f*s,1.198f,-.002f,.044f,.017f,dye: Tarnish),
                    S(.248f*s,1.159f,-.198f,.045f,.017f));
                for (int j=0;j<4;j++)
                    suit.Oval(Brass,V(s*(.139f+.037f*j),.667f+.072f*j,.08f+.024f*j),
                        V(.029f,.029f,.023f),default,9);
                // Oxygen cylinders strapped low to the back, linked over the collar.
                float x=.158f*s;
                suit.Loft(Verdigris,20,0,S(x,.546f,-.528f,.018f),
                    S(x,.572f,-.536f,.096f),S(x,.618f,-.539f,.134f,dye: Iron),
                    S(x,.684f,-.524f,.139f,dye: Steel),S(x,.717f,-.507f,.139f,dye: Tar),
                    S(x,1.138f,-.426f,.141f),S(x,1.183f,-.416f,.145f,dye: Steel),
                    S(x,1.236f,-.405f,.127f,dye: Verdigris),S(x,1.277f,-.401f,.061f),
                    S(x,1.318f,-.394f,.054f,dye: Brass),S(x,1.319f,-.394f,.002f));
                // Grown through a split strap, no longer attached to the helmet.
                suit.Loft(Tar,14,-1,S(x,1.29f,-.395f,.047f),
                    S(s*.267f,1.491f,-.451f,.052f,dye: Rubber),S(s*.475f,1.551f,-.357f,.047f),
                    S(s*.56f,1.417f,-.24f,.042f),S(s*.524f,1.247f,-.131f,.045f,dye: Copper),
                    S(s*.42f,1.12f,-.063f,.056f,dye: Verdigris));
                for (int i=0;i<5;i++)
                    suit.Ring(i==0 ? Brass : Iron,V(s*(.55f-i*.01f),1.371f-i*.024f,-.207f+i*.014f),
                        V(-.4f*s,-1,.58f),.049f,.008f,12,5);
            }

            // Weight plate with the remnants of a mechanical depth gauge.
            suit.Box(Copper,V(0,.88f,.174f),V(.322f,.342f,.085f),.03f,V(22,0,0));
            suit.Box(Tar,V(0,.884f,.201f),V(.29f,.297f,.069f),.023f,V(22,0,0));
            var at = V(0,.871f,.26f);
            suit.Rod(Tarnish,at-Vector3.forward*.067f,at,.128f,.127f,28);
            suit.Rod(Ivory,at,at+Vector3.forward*.01f,.112f,-1,28);
            for (int j=-5;j<=5;j++)
            {
                var d = V(Sin(j*.367f),Cos(j*.367f),0);
                suit.Rod(j>3 ? Red : Ink,at+.076f*d+Vector3.forward*.012f,at+.098f*d+Vector3.forward*.012f,.004f,-1,6);
            }
            p.minute=Joint(p.body,"Глубиномер",at+Vector3.forward*.021f);
            var needle = new Sculpt();
            needle.Rod(Red,V(0,-.026f,0),V(0,.096f,0),.011f,.002f,7);
            needle.Oval(Tarnish,default,V(.032f,.032f,.022f),default,10);
            needle.Bake(this,p.minute,false);
            suit.Bake(this,p.body);
            portArm=MakeDiverArm(p.body,-1);
            starboardArm=MakeDiverArm(p.body,1);
            p.legL=MakeFlipper(p.body,-1);
            p.legR=MakeFlipper(p.body,1);
            MakeDiverHelmet(p);
            return p;
        }

        Transform MakeFlipper(Transform body, int side)
        {
            var hip=Joint(body,"Свинцовый башмак",V(side*.184f,.39f,-.327f));
            var leg=new Sculpt();
            leg.Loft(Boot,20,-1,S(0,0,0,.14f),
                S(.129f*side,-.06f,.087f,.151f,.131f),S(.191f*side,-.154f,.137f,.14f,.135f,dye: Tar),
                S(.189f*side,-.207f,.089f,.136f,.138f,dye: Leather),
                S(.162f*side,-.25f,-.097f,.097f,.093f),S(.113f*side,-.254f,-.275f,.115f,.113f),
                S(.054f*side,-.261f,-.432f,.091f,.081f,dye: Ink),
                S(.041f*side,-.262f,-.498f,.094f,.087f,dye: Copper),
                S(.029f*side,-.263f,-.542f,.099f,.093f,dye: Rubber));
            leg.Box(Rubber,V(.017f*side,-.277f,-.62f),V(.219f,.19f,.341f),.057f);
            leg.Box(Iron,V(.017f*side,-.337f,-.652f),V(.25f,.094f,.385f),.03f);
            for (int k=0;k<4;k++)
                leg.Box(Tarnish,V(.017f*side,-.295f,-.587f-.059f*k),V(.246f,.149f,.019f),.009f);
            leg.Bake(this,hip);
            return hip;
        }

        const float LimbLength=.678f;

        DiverArm MakeDiverArm(Transform body,int side)
        {
            var arm=new DiverArm {
                shoulder=V(side*.419f,1.041f,-.077f),
                upper=Joint(body,"Плечо"), forearm=Joint(body,"Наруч"), palm=Joint(body,"Перепонки")
            };
            var sleeve=new Sculpt();
            sleeve.Loft(Boot,24,.076f,S(0,-LimbLength,.004f,.103f),
                S(0,-.642f,.004f,.139f,.129f,dye: Tar),S(.006f*side,-.57f,0,.097f,.11f),
                S(0,-.501f,0,.125f,.125f,dye: Coal),S(0,-.467f,0,.113f),
                S(-.007f*side,-.391f,0,.143f,.136f),S(0,-.349f,0,.121f,.137f,dye: Tar),
                S(.011f*side,-.257f,0,.157f,.149f),S(.012f*side,-.222f,0,.156f,.149f,dye: Brine),
                S(0,-.132f,0,.173f,.175f),S(0,.003f,0,.185f,.189f),
                S(0,.104f,0,.111f,.114f,dye: Verdigris),S(0,.118f,0,.007f));
            sleeve.Bake(this,arm.upper);

            var fore=new Sculpt();
            fore.Loft(Tar,20,.054f,S(0,-LimbLength,0,.067f,.059f,dye: Kelp),
                S(0,-.628f,0,.086f,.083f),S(0,-.604f,0,.105f,.097f,dye: Brass),
                S(0,-.574f,0,.111f,.106f,dye: Copper),S(0,-.563f,0,.093f,.092f),
                S(.013f*side,-.384f,.011f,.096f,.104f,dye: Boot),
                S(.019f*side,-.324f,.018f,.111f),S(0,-.26f,0,.097f,.098f,dye: Ink),
                S(0,-.19f,0,.125f,.124f),S(0,-.08f,0,.113f,.115f,dye: Rubber),
                S(0,0,0,.139f,.144f,dye: Verdigris),S(0,.041f,0,.088f,.081f));
            for (int j=0;j<3;j++)
            {
                float y=-.231f-.123f*j;
                fore.Tendon(j==2 ? Brine : Pewter,.008f,V(side*.091f,y,-.021f),
                    V(side*.14f,y-.01f,.039f),V(side*.063f,y-.014f,.116f),
                    V(-.019f,y-.028f,.099f));
                Barnacle(fore,V(.073f*side,y+.034f,.086f),V(.62f*side,.23f,.76f),.038f-.006f*j);
            }
            fore.Bake(this,arm.forearm);

            var web=new Sculpt();
            web.Oval(Brine,V(0,-.035f,.069f),V(.264f,.149f,.248f),V(17,0,0),22);
            // Palmate fingers fan out on contact. Between each pair a thin
            // membrane folds back on itself, with a bright margin at the edge.
            for (int j=0;j<5;j++)
            {
                float x=side*(j-2), z=.406f-.041f*Abs(x);
                var a=V(.048f*x,-.046f,.109f);
                var b=V(.077f*x,-.021f,z*.57f);
                var c=V(.104f*x,-.069f,z*.85f);
                var tip=V(.107f*x-side*.02f,-.118f,z);
                web.Tendon(Brine,.032f,a,b,c,tip,Pewter);
                web.Oval(Kelp,b,V(.058f,.057f,.079f),default,10);
                web.Tendon(Kelp,.011f,V(.018f*x,.011f,-.041f),V(.041f*x,.047f,.069f),
                    b+Vector3.up*.034f,c);
                if (j==4) continue;
                float mid=side*(j-1.5f);
                web.Loft(Verdigris,10,-1,S(mid*.042f,-.063f,.083f,.028f,.009f),
                    S(mid*.073f,-.051f,.163f,.054f,.012f),
                    S(mid*.084f,-.039f,.213f,.045f,.011f,dye: Brine));
            }
            web.Bake(this,arm.palm);
            return arm;
        }

        void AnimateDiver(float dt, Puppet p, bool hunting, float tide)
        {
            var g=new Gait(p,dt,hunting);
            float wet=tide<0 ? SmoothStep(0,1,-tide*2) : 0;
            float pressure=wet>0 ? wet : SmoothStep(0,1,1-tide/3f);
            float swell=.5f+.5f*g.breath;
            float surge=Max(g.hunt,wet);
            float pulse=Sin(g.beat+2*Sin(g.beat));
            float height=.023f*g.lift+.016f*swell+.08f*wet;
            p.body.localPosition=V(.053f*g.step,height,.051f*g.hunt);
            p.head.localPosition=V(-.013f*g.step,1.411f+.018f*swell-.056f*pressure,.204f+.062f*g.hunt);
            p.head.localRotation=Quaternion.Euler(4+7*g.breath-11*pressure-9*g.hunt,
                -6*g.step+(11*pulse-5)*(1-surge),-9+5*g.step+14*g.snap);
            p.minute.localRotation=Quaternion.Euler(0,0,85-189*pressure+4*g.breath+4*Sin(g.beat*23));
            p.jaw.localRotation=Quaternion.Euler(2+7*swell+8*pressure+22*g.hunt+3*Sin(7*g.beat),0,2*g.breath);
            p.iris.localScale=V(1,.54f+.19f*swell+.46f*pressure,1);
            p.hornL.localRotation=Quaternion.Euler(0,-9-36*pressure-7*g.breath,0);
            p.hornR.localRotation=Quaternion.Euler(0,12+32*pressure+5*g.breath,0);
            p.legL.localRotation=Quaternion.Euler(4*wet+3*Max(0,g.step),4*g.step,0);
            p.legR.localRotation=Quaternion.Euler(4*wet+3*Max(0,-g.step),-4*g.step,0);
            float stroke=Clamp01(p.motion*1.95f);
            float reach=Cos(p.stride)*stroke;
            PlantPalm(portArm,-1,-g.step,reach,surge,height);
            PlantPalm(starboardArm,1,g.step,-reach,surge,height);
        }

        static void PlantPalm(DiverArm arm, int side, float step, float recovery, float surge, float rise)
        {
            // Equal-length bones meet in a plane through the wrist, biased out
            // and back. The open part of each stroke reaches above the water.
            float open=Max(0,recovery);
            var wrist=V(side*(.497f+open*.072f),.121f-rise+open*(.161f+.39f*surge),
                .283f+step*.274f+.164f*surge);
            var span=wrist-arm.shoulder;
            var pole=V(.83f*side,0,-1);
            var outward=Vector3.Cross(span,Vector3.Cross(pole,span)).normalized;
            float radius=Sqrt(Max(0,LimbLength*LimbLength-.25f*span.sqrMagnitude));
            var elbow=arm.shoulder+.5f*span+radius*outward;
            PlaceSleeve(arm.upper,arm.shoulder,elbow);
            PlaceSleeve(arm.forearm,elbow,wrist);
            arm.palm.localPosition=wrist;
            arm.palm.localRotation=Quaternion.Euler(-open*(18+22*surge),side*(10-24*open),side*13*open);
        }

        static void PlaceSleeve(Transform sleeve, Vector3 a, Vector3 b)
        {
            var d=b-a;
            sleeve.localPosition=a;
            sleeve.localRotation=Quaternion.FromToRotation(Vector3.down,d);
            sleeve.localScale=V(1,d.magnitude/LimbLength,1);
        }
    }
}
