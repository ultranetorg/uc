import { memo } from "react"

export interface TracksTableProps {
  label: string
  columns: string[]
  rows: (string | undefined)[][]
}

export const TracksTable = memo(({ label, columns, rows }: TracksTableProps) => (
  <div className="flex flex-col gap-2 xl:flex-row xl:gap-6">
    <span className="text-2xs leading-4 font-medium xl:w-26 xl:shrink-0 xl:py-1">{label}:</span>
    <div className="overflow-x-auto xl:min-w-0 xl:flex-1">
      <table className="w-full text-left text-2sm leading-5">
        <thead>
          <tr className="text-2xs leading-4 text-gray-500">
            {columns.map(x => (
              <th key={x} className="py-1 pr-4 font-normal whitespace-nowrap">
                {x}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row, i) => (
            <tr key={i} className="border-t border-gray-300">
              {row.map((cell, j) => (
                <td key={j} className="py-1 pr-4 align-top">
                  {cell ?? "-"}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </div>
))
