using Godot;
using LongCentury.Sim;

public partial class SimTitle : Node
{
    public override void _Ready()
    {
        var title = GetParent<Label>();
        title.Text += $"\nC# simulation check · {new Rng(7).NextUInt32()}";
    }
}
