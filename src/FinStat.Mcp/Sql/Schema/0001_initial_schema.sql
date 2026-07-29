create table companies (
    id                    integer generated always as identity primary key,
    registration_number   varchar(255) not null,
    country               char(3) not null,
    name                  text not null,
    eng_name              text,
    sector                text,
    industry              text,
    description           text,
    website               text,
    founded_year          integer,
    employees             integer,
    currency              char(3) not null default 'USD',
    fiscal_year_end_month integer not null default 12
        check (fiscal_year_end_month between 1 and 12),
    constraint uq_companies_country_regnum unique (country, registration_number)
);

create table metric_definitions (
    metric_code   varchar(50) primary key,
    statement     varchar(2) not null check (statement in ('IS', 'BS', 'CF')),
    display_order integer not null unique,
    display_name  text not null,
    meaning       text not null,
    -- addition: contributes positively / is a balance; deduction: stored positive, subtracted in derivations;
    -- signed: carries its natural sign (cash flows)
    direction     varchar(10) not null check (direction in ('addition', 'deduction', 'signed'))
);

-- Narrow fact table: absent metrics are absent rows. All values in USD thousands.
create table financial_statement_values (
    company_id  integer not null references companies (id),
    year        integer not null,
    metric_code varchar(50) not null references metric_definitions (metric_code),
    value       numeric not null,
    primary key (company_id, year, metric_code)
);
