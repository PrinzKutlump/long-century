using Godot;
using LongCentury.Sim;

public partial class SimTitle : Label
{
    public override void _Ready()
    {
        Text += $"\nC# simulation check · {new Rng(7).NextUInt32()}";
    }
}
