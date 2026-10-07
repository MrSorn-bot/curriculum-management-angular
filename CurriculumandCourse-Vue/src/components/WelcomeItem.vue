<template>
  <div class="relative mt-8 flex lg:mt-0 lg:py-1.5 lg:pr-0 lg:pb-4 lg:pl-8 lg:before:absolute lg:before:top-0 lg:before:bottom-1/2 lg:before:left-0 lg:before:border-l lg:before:border-slate-200 lg:after:absolute lg:after:top-1/2 lg:after:bottom-0 lg:after:left-0 lg:after:border-l lg:after:border-slate-200 first:lg:before:hidden last:lg:after:hidden">
    <i class="flex h-8 w-8 place-content-center place-items-center text-slate-700 lg:absolute lg:-left-6 lg:top-1/2 lg:h-12 lg:w-12 lg:-translate-y-1/2 lg:rounded-lg lg:border lg:border-slate-200 lg:bg-white">
      <slot name="icon"></slot>
    </i>
    <div class="ml-4 flex-1">
      <h3 class="mb-1.5 text-lg font-medium text-slate-900">
        <slot name="heading"></slot>
      </h3>
      <slot></slot>
    </div>
  </div>
</template>
