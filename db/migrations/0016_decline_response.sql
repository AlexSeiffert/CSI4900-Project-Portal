create function public.respond_to_inquiry_with_status(p_inquiry_id uuid, p_accept boolean)
returns public.inquiry_status
language plpgsql security definer set search_path = public as $$
declare result public.inquiry_status;
begin
  perform public.respond_to_inquiry(p_inquiry_id, p_accept);
  select status into result from public.inquiries where id = p_inquiry_id;
  return result;
end;
$$;

revoke all on function public.respond_to_inquiry_with_status(uuid, boolean) from public, anon;
grant execute on function public.respond_to_inquiry_with_status(uuid, boolean) to authenticated;
