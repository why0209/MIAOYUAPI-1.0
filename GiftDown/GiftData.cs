using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WebApplicationAPI.GiftDown
{
    public class roomGiftList
    {
        public int code { get; set; }
        public string message { get; set; }
        public int ttl { get; set; }
        public Data data { get; set; }
    }

    public class Data
    {
        public List[] list { get; set; }
        public Combo_Resources[] combo_resources { get; set; }
        public Guard_Resources[] guard_resources { get; set; }
        public Naming_Gift naming_gift { get; set; }
        public Send_Disable_Msg send_disable_msg { get; set; }
    }

    public class Naming_Gift
    {
        public Text text { get; set; }
    }

    public class Text
    {
        public string app_user { get; set; }
        public string app_user_selected { get; set; }
        public string web_user { get; set; }
        public string web_user_selected { get; set; }
        public string combo_user { get; set; }
        public string combo_anchor { get; set; }
        public string vtr { get; set; }
    }

    public class Send_Disable_Msg
    {
        public string gift_for_owner { get; set; }
        public string no_send_obj { get; set; }
        public string no_fans_incr { get; set; }
        public string jump_fans_url { get; set; }
        public string web_no_fans_incr { get; set; }
    }

    public class List
    {
        public int id { get; set; }
        public string name { get; set; }
        public int price { get; set; }
        public int type { get; set; }
        public string coin_type { get; set; }
        public int bag_gift { get; set; }
        public int effect { get; set; }
        public string corner_mark { get; set; }
        public string corner_background { get; set; }
        public int broadcast { get; set; }
        public int draw { get; set; }
        public int stay_time { get; set; }
        public int animation_frame_num { get; set; }
        public string desc { get; set; }
        public string rule { get; set; }
        public string rights { get; set; }
        public int privilege_required { get; set; }
        public Count_Map[] count_map { get; set; }
        public string img_basic { get; set; }
        public string img_dynamic { get; set; }
        public string frame_animation { get; set; }
        public string gif { get; set; }
        public string webp { get; set; }
        public string full_sc_web { get; set; }
        public string full_sc_horizontal { get; set; }
        public string full_sc_vertical { get; set; }
        public string full_sc_horizontal_svga { get; set; }
        public string full_sc_vertical_svga { get; set; }
        public string bullet_head { get; set; }
        public string bullet_tail { get; set; }
        public int limit_interval { get; set; }
        public int bind_ruid { get; set; }
        public int bind_roomid { get; set; }
        public int gift_type { get; set; }
        public int combo_resources_id { get; set; }
        public int max_send_limit { get; set; }
        public int weight { get; set; }
        public long goods_id { get; set; }
        public int has_imaged_gift { get; set; }
        public string left_corner_text { get; set; }
        public string left_corner_background { get; set; }
        public Gift_Banner gift_banner { get; set; }
        public int diy_count_map { get; set; }
        public int effect_id { get; set; }
        public string first_tips { get; set; }
        public int[] gift_attrs { get; set; }
        public string corner_mark_color { get; set; }
        public string corner_color_bg { get; set; }
        public Web_Light web_light { get; set; }
        public Web_Dark web_dark { get; set; }
    }

    public class Gift_Banner
    {
        public string app_pic { get; set; }
        public string web_pic { get; set; }
        public string left_text { get; set; }
        public string left_color { get; set; }
        public string button_text { get; set; }
        public string button_color { get; set; }
        public string button_pic_color { get; set; }
        public string jump_url { get; set; }
        public int jump_to { get; set; }
        public string web_pic_url { get; set; }
        public string web_jump_url { get; set; }
    }

    public class Web_Light
    {
        public string corner_mark { get; set; }
        public string corner_background { get; set; }
        public string corner_mark_color { get; set; }
        public string corner_color_bg { get; set; }
    }

    public class Web_Dark
    {
        public string corner_mark { get; set; }
        public string corner_background { get; set; }
        public string corner_mark_color { get; set; }
        public string corner_color_bg { get; set; }
    }

    public class Count_Map
    {
        public int num { get; set; }
        public string text { get; set; }
        public string desc { get; set; }
        public string web_svga { get; set; }
        public string vertical_svga { get; set; }
        public string horizontal_svga { get; set; }
        public string special_color { get; set; }
        public int effect_id { get; set; }
    }

    public class Combo_Resources
    {
        public int combo_resources_id { get; set; }
        public string img_one { get; set; }
        public string img_two { get; set; }
        public string img_three { get; set; }
        public string img_four { get; set; }
        public string color_one { get; set; }
        public string color_two { get; set; }
    }

    public class Guard_Resources
    {
        public int level { get; set; }
        public string img { get; set; }
        public string name { get; set; }
    }

}
