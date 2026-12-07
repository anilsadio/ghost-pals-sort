namespace GhostPalsSort.Editor.Tools
{
    // Spec grammar is documented in LevelSpecParser. Pals are listed bottom to top.
    public static class SampleLevels
    {
        public static readonly string[] Specs =
        {
            // L1-4: core only
            "T4:RBYR|T4:BYRB|T4:YRBY|T4:|T4:",
            "T4:GOTR|T4:OTRG|T4:TRGO|T4:RGOT|T4:|T4:",
            "T4:PKYO|T4:YYPK|T4:OKPO|T4:KOYP|T4:|T4:",
            "T4:GTBW|T4:RGWB|T4:TRGW|T4:BWTR|T4:RBGT|T4:|T4:",

            // L5-7: Mystery Pal
            "T4:?GRPW|T4:P?RGW|T4:R?WPG|T4:GPRW|T4:|T4:",
            "T4:?BOYT|T4:K?YBO|T4:T?KOY|T4:YB?TK|T4:?OTKB|T4:|T4:",
            "T4:?R?OGP|T4:?G?PWL|T4:?W?LRO|T4:?O?RPG|T4:?L?GOW|T4:?P?WLR|T4:|T4:",

            // L8-10: Color tube and reserves
            "T4@R:YGBR|T4:RBYG|T4:GYRB|T4:BRGY|T4:|T4:|R2:|R2:",
            "T4@P:WKTO|T4:POKW|T4:TPWK|T4:OWPT|T4:KTOP|T4:|R3:|R2:",
            "T4@G:OBYK|T4@T:GKOY|T4:TOGB|T4:YTKG|T4:BGTO|T4:KYBT|T4:|R3:|R3:|R2:",

            // L11-13: Covered tube
            "T4:POWK|T4:WPOP|T4:OKPW|T4C(P):KOWK|T4:|T4:",
            "T4:R?YTB|T4:BRYG|T4:YRTG|T4:RYBT|T4C(Y):GTBG|T4:|T4:|R2:",
            "T4:WBGO|T4:KWLB|T4:GWOK|T4:BLGW|T4C(W):LOLK|T4C(L):BGOK|T4:|T4:|R2:",

            // L14-16: Pal Giver (always one slot; queue head is taken first)
            "T4:BRGY|T4:GBRG|T4:RBGY|T4:|T4:|G1:queue=RYBY",
            "T4:TOPW|T4:WPKT|T4:OKTP|T4:OW|T4:|T4:|G1:queue=OTKPWK",
            "T4:BRGL|T4:?RBYL|T4:?BRGY|T4:|T4:|T4:|R2:|G1:queue=YLGB|G1:queue=RLGY",

            // L17-18: mixed obstacles, larger capacity
            "cap=5 T5@Y:GBPYO|T5:Y?GRKB|T5:P?GOBY|T5:RPGK|T5:KO?GR|T5:BYP|T5C(G):OKYRO|T5:|T5:|R3:|G1:queue=PBRK",
            "cap=6 T6@G:ROYGTG|T6:Y?GR?TBP|T6:G?TBR?PW|T6:T?BPWRO|T6:B?PWOYR|T6:R?P?WOYG|T6C(R):OYTWBG|T6:|T6:|R3:|R2:|G1:queue=OTPBYW"
        };
    }
}
