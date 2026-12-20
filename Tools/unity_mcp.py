"""Unity MCP 서버(mcpforunityserver)에 stdio로 붙어 도구를 차례로 부른다.
  uv run --with mcp python Tools/unity_mcp.py list
  uv run --with mcp python Tools/unity_mcp.py call read_console '{"action":"get"}' [도구 '{json}' ...]
"""
import asyncio, base64, json, os, sys
from pathlib import Path
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client
UVX = os.getenv('UNITY_MCP_UVX', '/mnt/c/Users/dbcod/AppData/Local/Microsoft/WinGet/Links/uvx.exe')

async def main(a):
    env = dict(os.environ, DISABLE_TELEMETRY='true', WSLENV='DISABLE_TELEMETRY')
    p = StdioServerParameters(command=UVX, args=['--from', 'mcpforunityserver', 'mcp-for-unity', '--transport', 'stdio'], env=env, cwd='/mnt/c')
    async with stdio_client(p, errlog=open(os.devnull, 'w')) as (r, w), ClientSession(r, w) as s:
        await s.initialize()
        if a[0] == 'list':
            print(*sorted(t.name for t in (await s.list_tools()).tools)); return
        for k, (tool, args) in enumerate(zip(a[1::2], a[2::2])):
            res = await s.call_tool(tool, json.loads(args))
            for c in res.content:
                if c.type == 'image': f = Path(f'mcp_image_{k}.png'); f.write_bytes(base64.b64decode(c.data)); print(f)
                else: print(f'[{tool}]', getattr(c, 'text', '')[:4000])
asyncio.run(main(sys.argv[1:]))
