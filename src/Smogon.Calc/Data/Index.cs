using I = Smogon.Calc.Data.Interface;

namespace Smogon.Calc.Data;

public static class Generations
{
    public static I.Generation get(int gen)
    {
        return new Generation(gen);
    }

    private sealed class Generation : I.Generation
    {
        public int num { get; set; }

        public I.Abilities abilities { get; set; }
        public I.Items items { get; set; }
        public I.Moves moves { get; set; }
        public I.Species species { get; set; }
        public I.Types types { get; set; }
        public I.Natures natures { get; set; }

        public Generation(int num)
        {
            this.num = num;

            this.abilities = new Abilities(num);
            this.items = new Items(num);
            this.moves = new Moves(num);
            this.species = new Species(num);
            this.types = new Types(num);
            this.natures = new Natures();
        }
    }
}
