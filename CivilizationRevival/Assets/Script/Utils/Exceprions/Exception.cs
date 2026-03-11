using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

internal class FileNotFoundException : Exception
{
    public FileNotFoundException(string msg) : base($"预计位于 {msg} 的文件不存在") { }
}

internal class PathIsNullException: Exception
{
    public PathIsNullException() : base($"路径为空") { }
}
