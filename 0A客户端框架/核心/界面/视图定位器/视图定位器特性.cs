using System;

namespace _壁纸引擎工具箱.核心.界面
{
    [AttributeUsage(AttributeTargets.Class)]
    public class 视图定位器注册视图Attribute : Attribute
    {
        public Type 视图类型 { get; }
        /// <summary>
        /// 参数为视图类型: typeof(目标视图)
        /// </summary>
        public 视图定位器注册视图Attribute(Type 视图类型) => this.视图类型 = 视图类型;
    }
}
