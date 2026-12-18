using static UnityEngine.Mathf;

namespace Depot
{
    internal sealed partial class SoundBank
    {
        void AcrossRiver(Voice listener)
        {
            var helm = new Resonance(174,49);
            var breath = Clip("Under the jetty",1.94f,(t,n) =>
            {
                float air = .52f*helm.Filter(n)+.14f*n;
                float airlock = Exp(-5*Abs(t-.39f))+.67f*Exp(-7*Abs(t-1.08f));
                float rising = Tone(111+16*t,t)*Exp(-13*Abs(t-1.25f));
                return airlock*air+.31f*rising+.22f*Chink(t-.65f,396);
            },.31f);
            var swell = new Resonance(296,114);
            var wash = Clip("Waterline",1.38f,(t,n) =>
            {
                float hit = Strike(t-.033f,12)+.28f*Strike(t-.17f,9);
                return (.27f*Tone(98-26*t,t)+.48f*n)*hit +
                    (swell.Filter(n)*.40f+.16f*n)*Exp(-4.3f*Abs(t-.295f));
            },.39f);
            var clack = Clip("Missing frame",1.03f,(t,n) =>
                .72f*TickTooth(t-.02f,538,n)+.56f*TickTooth(t-.084f,483,n)+
                .56f*TickTooth(t-.158f,513,n)+.51f*TickTooth(t-.569f,714,n),.28f);
            var spool = new Resonance(784,286);
            var cut = Clip("Cut to black",1.57f,(t,n) =>
            {
                float drag = Clamp01(t*20)*Clamp01((.69f-t)*6);
                float phase = Repeat(16*t-9*t*t,1);
                return drag*(.43f*spool.Filter(n)+.38f*n*Exp(-9*phase)+.19f*Tone(185-61*t,t)) +
                    .57f*Strike(t-.63f,15)*(.72f*n+.46f*Tone(81,t))+.18f*Chink(t-.67f,626);
            },.38f);
            visitors[(int)Contract.Harbour,0]=listener;
            visitors[(int)Contract.Harbour,1]=new Voice(breath,wash);
            visitors[(int)Contract.Cinema,0]=listener;
            visitors[(int)Contract.Cinema,1]=new Voice(clack,cut);
            arrival[(int)Contract.Harbour]=new[]
            {
                new Cue(.42f,wash,.63f), new Cue(3.21f,reed,.47f), new Cue(4.63f,metal,.36f),
                new Cue(6.11f,wash,.85f), new Cue(6.85f,breath,.84f)
            };
            arrival[(int)Contract.Cinema]=new[]
            {
                new Cue(.44f,clack,.72f), new Cue(2.94f,paper,.54f), new Cue(4.62f,clack,.64f),
                new Cue(6.15f,relay,.69f), new Cue(7.07f,cut,.78f)
            };
        }
    }
}
