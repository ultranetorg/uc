import { Fragment, memo } from "react"
import { Link } from "react-router-dom"

import { Party } from "types"

export type PartyLinksProps = {
  parties: Party[]
}

export const PartyLinks = memo(({ parties }: PartyLinksProps) => (
  <>
    {parties.map((x, i) => (
      <Fragment key={x.name + i}>
        {i > 0 && ", "}
        {x.uri ? (
          <Link to={x.uri} target="_blank" title={x.uri} className="hover:underline">
            {x.name}
          </Link>
        ) : (
          x.name
        )}
      </Fragment>
    ))}
  </>
))
