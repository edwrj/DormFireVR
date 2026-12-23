using UnityEngine;
using static UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Corridor-end modules for the aligned wing only. Coordinates are in the
// unmirrored 21 wing. Begin(..., hand) reflects every surface and solid for 20.
// Deliberately keep service panels in the static mesh: no hinges or prompts.
public static partial class CampusBuilder
{
    const float TailWindowX = -33.75f;
    const int PanelGrey = 0x53565a, PanelTrim = 0x414548;

    static void CorridorEnds(Transform wing,int building,bool street=false)
    {
        int hand = building==21?1:-1;
        float shift = building==21?3.26f:5.14f;
        float head = 27.38f+shift;
        float span = head-TailWindowX;
        float center = (head+TailWindowX)*.5f;

        for(int f=0;f<=(street?0:6);f++)
        {
            var level=wing.Find(f+"F");
            var old=level.Find("Gallery");
            int order=old.GetSiblingIndex();
            Obj.DestroyImmediate(old.gameObject);
            Begin(null,street?$"Entry{building}_Gallery":$"Corridor{building}_{f}F_Gallery",default,hand);

            // The shell is lengthened outside the dorm modules: no scaling of
            // rooms, staircase landings, interior furniture or room colliders.
            B(Tile,center,-.10f,.30f,span-.16f,.20f,3.32f,"Corridor",.608f);
            B(White,center,3.08f,.30f,span-.16f,.24f,3.04f,"Ceiling",.608f);
            // Narrow black border tile against both skirtings. The end returns
            // butt into the sides without coplanar overlap or floor colliders.
            foreach(int k in new[]{-1,1})
            {
                Panel(new(center,.003f,.30f+k*1.435f),right*(span-.16f),forward*.17f,63,Frame);
                Panel(new(center+k*(span*.5f-.165f),.003f,.30f),right*.17f,forward*2.70f,63,Frame);
            }
            for(int i=0;i<14;i++)
            {
                float x=BayCenter(i);
                Light(x,2.925f,.30f);
                if(i==4||i==10)Notice(x-2.10f,1.78f,1,i==4?13:14);
                if(i==4||i==12)Sign(33,x+1.42f,.39f,1.81f,.57f,.22f);
            }
            Light(-32.37f,2.925f,.30f);
            Light((head+27.3f)*.5f,2.925f,.30f);
            EndSign(-28.50f);
            EndSign(19.60f+shift);
            CloseGalleryEnd(TailWindowX,-1,f);
            CloseGalleryEnd(head,1,f,street);
            End();
            group.SetParent(level,false);
            group.name="Gallery";
            group.SetSiblingIndex(order);
        }

        if(street)return;
        var roof=wing.Find("Roof");
        int place=roof.GetSiblingIndex();
        Obj.DestroyImmediate(roof.gameObject);
        Begin(null,$"Corridor{building}_Roof",default,hand);
        // Cover the entire balcony extent as well as the new utility returns.
        B(Stone,center,23.70f,.30f,span+.44f,.20f,20.44f,"Roof");
        foreach(int k in new[]{-1,1})
        {
            float edge=k>0?head:TailWindowX;
            B(Cream,center,24.05f,.30f+k*10.06f,span+.16f,.50f,.20f);
            B(Cream,edge,24.05f,.30f,.20f,.50f,20.02f);
            B(Cream,edge,18,5.40f,.29f,4,4);
            Panel(new(edge+k*.158f,18,5.40f),forward*(k*3.7f*hand),up*2,building==21?31:30);
            float shaft=k>0?23.1f+shift:-29.4f;
            B(Red,shaft,24.80f,-5,k>0?8.20f:4.10f,2,6);
            B(Stone,shaft,25.88f,-5,k>0?8.60f:4.50f,.16f,6.50f);
        }
        End();
        group.SetParent(wing,false);
        group.name="Roof";
        group.SetSiblingIndex(place);
    }

    static void CloseGalleryEnd(float end,int direction,int floor,bool street=false)
    {
        bool tail=direction<0;
        float stop=end-direction*.08f, edge=tail?-31.50f:27.30f;
        float extension=Mathf.Abs(stop-edge);
        float center=(edge+stop)*.5f;

        // Wrap the blind service bays. The head stair has its own outside
        // gable, window and right-hand wall; no plaque on that plain return.
        B(Red,end,1.70f,6.17f,.16f,H,8.42f,"Gable");
        B(Red,center,1.70f,10.274f,extension,H,.16f,"Service facade");
        if(tail)
        {
            B(Red,end,1.70f,-5.21f,.16f,H,7.70f,"Gable");
            B(Red,center,1.70f,-8.98f,extension,H,.16f,"Service facade");
            B(Wall,center,1.70f,-1.36f,extension,H,.28f,"Electrical wall");
            B(Frame,center,.073f,-1.205f,extension,.146f,.03f);
            // Existing TailStair jambs flank the opening at -29.12.
            // Continue the black baseboard to the outer edges of both posts.
            B(Frame,-30.817f,.073f,-1.205f,1.366f,.146f,.03f);
            B(Frame,-27.703f,.073f,-1.205f,.806f,.146f,.03f);
        }
        // Even side gets a cabinet in the recess between the bedroom and the
        // electrical panel. Reuse the same recessed asset as the mid-corridor.
        float cabinet=tail?-32.08f:28.01f;
        float min=Mathf.Min(stop,edge), max=Mathf.Max(stop,edge);
        void Strip(float a,float b)
        {
            float m=(a+b)*.5f;
            B(Wall,m,1.70f,1.98f,b-a,H,.32f,"Service wall");
            B(Frame,m,.073f,1.805f,b-a,.146f,.03f);
        }
        Strip(min,cabinet-.405f);
        Strip(cabinet+.405f,max);
        B(Wall,cabinet,.126f,1.98f,.81f,.252f,.32f,"Plinth");
        B(Wall,cabinet,2.68f,1.98f,.81f,1.44f,.32f,"Head");
        B(Frame,cabinet,.073f,1.805f,.81f,.146f,.03f);
        int first=vertices.Count, child=group.childCount;
        Cabinet(cabinet);
        for(int i=first;i<vertices.Count;i++)vertices[i]+=forward*(mirror*.60f);
        for(int i=child;i<group.childCount;i++)group.GetChild(i).localPosition+=forward*(mirror*.60f);
        foreach(int k in new[]{-1,1})
            for(int i=0;i<2;i++)
                Panel(new(cabinet+k*.438f,.005f,1.5405f+i*.073f),right*.045f,forward*.073f,
                    63,(i%2==0)?0xffcf41:Frame);

        float station=end-direction*.62f;
        ServicePanel(station,1,tail?"Electrical 628 even":"Electrical 602 even");
        if(tail)ServicePanel(station,-1,"Electrical 628 odd");

        if(street){StreetDoor(end);return;}
        // Legacy lower-level doors and the unphotographed tail remain sealed.
        // 1F including its link, and all upper floors, use the photographed
        // green-framed end windows with a continuous sill and toe-kick.
        if(floor==0)
        {
            B(Wall,end,1.70f,.30f,.16f,H,3.32f,"End doors");
            Panel(new(end-direction*.09f,1.20f,.30f),forward*(-direction*1.96f*mirror),up*2.4f,36);
            Panel(new(end+direction*.09f,1.20f,.30f),forward*(direction*1.96f*mirror),up*2.4f,36);
            return;
        }
        float width=tail?2.85f:2.32f;
        float pier=(3.32f-width)*.5f;
        float sill=tail?.96f:1.04f;
        float lintel=tail?2.90f:2.86f;
        float height=lintel-sill, middle=(sill+lintel)*.5f;
        B(Wall,end,sill*.5f,.30f,.16f,sill,3.32f,"Sill");
        B(Wall,end,(H+lintel)*.5f,.30f,.16f,H-lintel,3.32f,"Lintel");
        B(Frame,stop-direction*.012f,.073f,.30f,.024f,.146f,3.04f);
        B(Stone,stop-direction*.005f,sill,.30f,.13f,.04f,width+.07f);
        foreach(int k in new[]{-1,1})
        {
            B(Wall,end,middle,.30f+k*(width+pier)*.5f,.16f,height,pier,"End reveal");
            B(0x204345,end,middle,.30f+k*(width-.066f)*.5f,.083f,height,.066f);
        }
        int panes=tail?3:2;
        Hit("Glass",new(end,middle,.30f),new(.074f,height,width));
        foreach(float y in new[]{sill+.032f,lintel-.44f,lintel-.034f})
            B(0x214346,end,y,.30f,.08f,.066f,width);
        for(int i=1;i<panes;i++)
            B(0x1e4141,end,middle,.30f+width*((float)i/panes-.5f),.077f,height,.053f);
        for(int j=0;j<panes;j++)
            Panel(new(end,middle-.20f,.30f+width*((j+.17f)/panes-.5f)),forward*.012f,up*(height-.56f),63,0xbcd2ca);
    }

    static void ServicePanel(float x,int side,string label)
    {
        // One tall narrow steel leaf. The existing wall supplies collision;
        // this marker is only an address for the editor and visual QA.
        float z=side==1?1.82f:-1.22f;
        Node(label,group,Flip(new(x,1.075f,z)));
        void Part(int c,float u,float y,float inset,float w,float h,float d)
            =>B(c,x+u*side*mirror,y,z-side*inset,w,h,d);
        Part(PanelTrim,0,1.09f,.019f,.735f,2.18f,.040f);
        Part(0x252c30,0,1.076f,.041f,.677f,2.132f,.008f);
        Part(PanelGrey,0,1.077f,.046f,.652f,2.112f,.009f);
        foreach(float h in new[]{.25f,1.83f})
        {
            Part(0x33383a,-.335f,h,.055f,.018f,.14f,.028f);
            Part(0x7d8382,-.335f,h,.069f,.006f,.117f,.004f);
        }
        Part(0x393b39,.273f,.882f,.054f,.047f,.047f,.012f);
        Part(0x98938a,.273f,.882f,.064f,.033f,.034f,.01f);
        Part(0x322c29,.273f,.882f,.071f,.006f,.018f,.005f);
        Part(0x453830,.312f,.95f,.059f,.124f,.029f,.017f);
        foreach(float u in new[]{.263f,.353f})Part(0x867367,u,.95f,.066f,.026f,.045f,.016f);
        Part(0x756154,.314f,.956f,.075f,.131f,.011f,.012f);
        Part(0xb3afa5,0,.0125f,.035f,.66f,.025f,.076f);
    }

    static void EndSign(float x)
    {
        // 21 is viewed toward -X at 628 and +X at 602. The sign always
        // points at the stair bank, also when viewed from the opposite side.
        const float y=2.641f;
        foreach(float z in new[]{.06f,.54f})B(Frame,x,2.862f,z,.008f,.205f,.008f);
        B(0x616965,x,y,.30f,.046f,.232f,.71f);
        foreach(int side in new[]{-1,1})
        {
            float xf=x+side*.026f;
            Panel(new(xf,y,.30f),forward*.69f,up*.209f,63,0x087356);
            Panel(new(x+side*.028f,y,.392f),forward*(.457f*side*mirror),up*.17f,33);
            xf=x+side*.030f;
            Panel(new(xf,y,.075f),forward*.147f,up*.024f,63,0xeeffed);
            foreach(int k in new[]{-1,1})
                Panel(new(xf,y+k*.026f,.029f),new Vector3(0,k*.056f,.062f),new Vector3(0,k*.018f,-.017f),63,0xeeffed);
        }
    }
}

