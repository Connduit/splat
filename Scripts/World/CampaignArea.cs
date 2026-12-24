using Godot;

// Each pair marks mirrored positions on either side of the central aisle.
public sealed record CampaignArea(string Name, string Stone, string Story, Vector2[] Pillars,
    Vector2[] Patrols, string? Guardian = null)
{
    public static readonly CampaignArea[] Route =
    [
        new("Sunless Crypt", "30303d", "The dead have begun to toll the bells. Find Vey in the west.",
            [new(0,0),new(-256,-128),new(256,-128),new(256,192),new(-256,192),new(0,320),new(0,-320)], []),

        new("Mourning Road", "37343a", "A funeral procession left the road here. Only its escort remains.",
            [new(128,-192),new(128,0),new(128,192)],
            [new(320,0),new(160,-320)]),
        new("Bellfounders’ Court", "423333", "The founders cast three bells. Someone has cut out their tongues.",
            [new(320,-160),new(320,160),new(192,0),new(512,0)],
            [new(160,-256),new(384,48),new(128,320)]),
        new("The First Belfry", "483536", "Break the keeper’s grip on the first bell.",
            [new(128,-128),new(256,-128),new(384,-128),new(256,256)],
            [new(448,0),new(128,224),new(192,-320)], "Orra the Sexton"),

        new("Brine Steps", "263b40", "Saltwater pours from the broken bell. Follow it underground.",
            [new(448,0),new(320,-128),new(192,-256),new(192,192)],
            [new(128,-128),new(352,96),new(96,352),new(512,-96)]),
        new("Drowned Archive", "213841", "The flood spared a single line of ink. The bells are calling a king.",
            [new(256,-256),new(256,-128),new(256,0),new(256,128),new(256,256)],
            [new(128,-288),new(416,-160),new(448,96),new(128,256),new(608,0)]),
        new("Tide Chapel", "283449", "Silence the second bell before the tide reaches the throne.",
            [new(128,-192),new(384,-64),new(384,64),new(128,256)],
            [new(256,-288),new(512,-128),new(192,0),new(352,192),new(64,352)], "Neris of the Deep"),

        new("Ember March", "45302e", "The king’s guard still walks the road through the ash.",
            [new(128,64),new(256,-64),new(384,-192),new(384,192)],
            [new(160,-288),new(512,-128),new(320,64),new(192,224),new(64,384),new(640,32)]),
        new("Cinder Keep", "492a31", "The last bell hangs above the throne. Cut through the guard.",
            [new(192,-192),new(192,-64),new(192,192),new(448,0),new(448,128)],
            [new(96,-320),new(320,-192),new(320,0),new(608,0),new(320,256),new(96,352),new(512,-160)]),
        new("Throne of Ash", "382439", "End the king’s vigil and let the dead fall silent.",
            [new(128,-256),new(256,-192),new(384,-128),new(384,128),new(256,192),new(128,256)],
            [new(192,-352),new(512,-128),new(192,-64),new(640,0),new(192,64),new(512,128),new(128,352)], "The Ash King")
    ];
}
