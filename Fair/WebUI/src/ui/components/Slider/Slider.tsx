import { memo, useMemo, useState } from "react"
import { twMerge } from "tailwind-merge"

import type { Swiper as SwiperClass } from "swiper/types"
import { Swiper, SwiperSlide } from "swiper/react"
import { EffectFade, Navigation, Pagination } from "swiper/modules"

import "swiper/css"
import "swiper/css/effect-fade"
import "swiper/css/navigation"
import "swiper/css/pagination"

import "./styles.css"

import { SvgChevronLeftSm, SvgChevronRightSm } from "assets"

import { SlideContent } from "./SlideContent"
import { SliderProps } from "./types"
import { inferPoster, inferType } from "./utils"
import { VideoPlayOverlay } from "./VideoPlayOverlay"

export const Slider = memo(({ items }: SliderProps) => {
  const [swiper, setSwiper] = useState<SwiperClass | undefined>()
  const [slideIndex, setSlideIndex] = useState(0)

  const thumbs = useMemo(
    () =>
      items?.map(item => {
        const type = inferType(item.src)
        const isVideo = type !== "image"
        const thumbSrc =
          type === "youtube"
            ? (inferPoster(item.src) ?? item.poster)
            : (item.poster ?? (isVideo ? inferPoster(item.src) : item.src))
        return { src: thumbSrc, isVideo }
      }),
    [items],
  )

  if (!items || !items.length) {
    return <div className="aspect-750/416 w-full rounded-lg bg-gray-100 lg:max-w-187.5" />
  }

  return (
    <div className="flex w-full min-w-0 flex-col gap-3 lg:max-w-187.5">
      <div className="relative aspect-750/416 overflow-hidden rounded-lg bg-white">
        <Swiper
          className="size-full"
          effect="fade"
          modules={[EffectFade, Navigation, Pagination]}
          navigation={{
            nextEl: ".swiper-button-next",
            prevEl: ".swiper-button-prev",
          }}
          pagination={{
            clickable: true,
            // simple dots without extra labels
            renderBullet: (_: number, className: string) => `<div class="${className}"></div>`,
          }}
          onSwiper={setSwiper}
          onSlideChange={s => setSlideIndex(s.activeIndex)}
        >
          {items &&
            items.map((item, index) => (
              <SwiperSlide key={String(item.id ?? item.src ?? index)}>
                <SlideContent item={item} isActive={index === slideIndex} />
              </SwiperSlide>
            ))}
        </Swiper>

        <div className="swiper-button-prev absolute top-1/2 left-2 z-10 flex size-11 -translate-y-1/2 items-center justify-center rounded-full px-3">
          <SvgChevronLeftSm className="stroke-white" />
        </div>
        <div className="swiper-button-next absolute top-1/2 right-2 z-10 flex size-11 -translate-y-1/2 items-center justify-center rounded-full px-3">
          <SvgChevronRightSm className="stroke-white" />
        </div>
      </div>

      {thumbs && thumbs.length > 1 ? (
        <div className="flex gap-2 overflow-auto">
          {thumbs.map((t, idx) => (
            <button
              key={`${t.src}-${idx}`}
              type="button"
              onClick={() => swiper?.slideTo?.(idx)}
              className={twMerge(
                "h-15 w-24 shrink-0 cursor-pointer overflow-hidden rounded-md outline-hidden focus:outline-hidden focus-visible:outline-hidden",
                idx !== slideIndex && "opacity-60 hover:opacity-100",
              )}
            >
              <div className="relative size-full">
                {t.src ? (
                  <img src={t.src} alt="" className="size-full object-cover" />
                ) : (
                  <div className="h-15 w-24 bg-black/30" />
                )}
                {t.isVideo ? <VideoPlayOverlay /> : null}
              </div>
            </button>
          ))}
        </div>
      ) : null}
    </div>
  )
})
