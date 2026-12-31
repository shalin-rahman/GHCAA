// @vitest-environment jsdom
import { ExportUtil } from './export.util';

describe('ExportUtil.toCsv', () => {
    async function csvOf(rows: any[]): Promise<string> {
        const save = vi.spyOn(ExportUtil, 'saveFile').mockImplementation(() => undefined);
        ExportUtil.toCsv(rows, 'x');
        const blob = save.mock.calls[0][0];
        save.mockRestore();
        return new Promise(resolve => {
            const reader = new FileReader();
            reader.onload = () => resolve(String(reader.result).replace('\uFEFF', ''));
            reader.readAsText(blob);
        });
    }

    it.each(['=1+1', '+cmd', '-cmd', '@SUM(A1)'])('writes %s as text, not as a formula', async value => {
        expect(await csvOf([{ Name: value }])).toBe(`Name\n'${value}`);
    });

    it('leaves numbers alone, typed or as text', async () => {
        expect(await csvOf([{ A: -500, B: '-500.50', C: '+8801700000000' }])).toBe('A,B,C\n-500,-500.50,+8801700000000');
    });

    it('quotes commas, quotes and line breaks', async () => {
        expect(await csvOf([{ A: 'x, "y"', B: 'a\rb' }])).toBe('A,B\n"x, ""y""","a\rb"');
    });
});
